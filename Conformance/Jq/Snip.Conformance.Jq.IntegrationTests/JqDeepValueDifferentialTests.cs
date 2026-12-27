using System.Text;

namespace Snip.Conformance.Jq;

/// <summary>
/// Runs comparisons, equality and containment tests, merges and path edits at and past jq-1.8.2's depth limit through
/// <c>snip json</c> and the pinned jq and compares exit code, standard output and standard error byte for byte (ADR-0475).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class JqDeepValueDifferentialTests
{
    private const string Definitions = "def d(n): reduce range(n) as $i (0; [.]); def o(n): reduce range(n) as $i (0; {a: .}); "
        + "def p(n; l): reduce range(n) as $i (l; [.]); ";

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("d(10000) as $a | d(10000) as $b | $a == $b, $a != $b, $a < $b, ($a | contains($b))")]
    [DataRow("d(10001) as $a | d(10001) as $b | try ($a == $b) catch ., try ($a != $b) catch ., try ($a < $b) catch .")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a == $b")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a < $b")]
    [DataRow("d(10001) as $a | d(10001) as $b | [$a, $b] | sort")]
    [DataRow("d(10001) as $a | d(10001) as $b | [$a, $b] | unique")]
    [DataRow("d(10001) as $a | [$a] | (sort | length), (unique | length)")]
    [DataRow("d(10000) as $a | d(10000) as $b | [$a, $b] | group_by(.)")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a | contains($b)")]
    [DataRow("d(10001) as $a | d(10001) as $b | $a - $b, ($a | index($b))")]
    [DataRow("d(10002) as $a | d(10002) as $b | $a - $b")]
    [DataRow("d(10002) as $a | d(10002) as $b | $a | index($b)")]
    [DataRow("o(10000) as $a | o(10000) as $b | $a == $b, ($a | contains($b)), try ($a < $b) catch .")]
    [DataRow("o(10001) as $a | o(10001) as $b | try ($a == $b) catch ., try ($a | contains($b)) catch .")]
    [DataRow("d(1000000) as $a | d(1000000) as $b | try ($a == $b) catch .")]
    [DataRow("d(10001) as $a | $a == $a, [$a] == [$a], try ($a < $a) catch ., try ($a | contains($a)) catch .")]
    [DataRow("{y: 1, x: d(10001)} == {y: 2, x: d(10001)}, {x: d(10001)} == {y: d(10001)}")]
    [DataRow("try ({x: d(10001)} == {x: d(10001), z: 1}) catch ., ({y: 1, x: d(10001)} as $a | {x: d(10001)} | contains($a))")]
    [DataRow("d(10001) as $a | [$a, 1] | contains([1]), try ([1, $a] | contains([$a, 2])) catch .")]
    [DataRow("[nan] as $a | $a == $a, [nan] == [nan], ($a | contains($a))")]
    [DataRow("p(10001; {}) as $a | p(10001; {}) | . * . | length")]
    [DataRow("o(10001) * o(10001) | type, try (o(10002) * o(10002)) catch .")]
    [DataRow("try (0 | setpath([range(10001) | 0]; 1)) catch ., try getpath([range(10001) | 0]) catch ., try delpaths([[range(10001) | 0]]) catch .")]
    [DataRow("try (0 | setpath([range(10000) | 0]; 1)) catch .")]
    [DataRow("d(10000) | (.. | numbers) = 1 | type")]
    [DataRow("d(10001) | (.. | numbers) = 1 | type")]
    [DataRow("d(9999) | (.. | numbers) |= 1 | type")]
    [DataRow("d(10000) | (.. | numbers) |= 1 | type")]
    [DataRow("d(10000) | del(.. | numbers) | type")]
    [DataRow("d(10001) | del(.. | numbers) | type")]
    public async Task DeepValues_MatchJq(string program)
    {
        string? jq = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        if (jq is null)
        {
            Assert.Inconclusive($"jq is not installed: set {UpstreamEnvironment.VariableName("jq")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-jq-depth-");
        try
        {
            DifferentialCase differentialCase = new(["json"], ["-n", "-c", Definitions + program])
            {
                StandardInput = Encoding.UTF8.GetBytes(string.Empty),
                Environment = new Dictionary<string, string?> { ["JQ_COLORS"] = null, ["NO_COLOR"] = null, ["HOME"] = "nohome" },
            };

            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), jq, SnipExecutablePath)
                .RunAsync(differentialCase, new FixtureTreeBuilder(), Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            Assert.IsTrue(outcome.IsMatch, $"jq -n -c {program}{Environment.NewLine}{outcome.DifferenceReport}");
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
