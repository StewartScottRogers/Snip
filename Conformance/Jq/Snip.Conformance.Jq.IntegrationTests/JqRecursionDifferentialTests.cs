using System.Text;

namespace Snip.Conformance.Jq;

/// <summary>
/// Runs deep recursion outside tail position through <c>snip json</c> and the pinned jq-1.8.2 and compares exit code, standard output
/// and standard error byte for byte: one program for each kind of node that consumes a sub-generator's outputs (ADR-0412).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class JqRecursionDifferentialTests
{
    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) + 1 end; 1000000 | f")]
    [DataRow("def f: if . == 0 then [] else [. - 1 | f] end; 100000 | f | length")]
    [DataRow("def f: if . == 0 then 0 else -(. - 1 | f) end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) | . + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | f) as $x | $x + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then true else if (. - 1 | f) then true else false end end; 20000 | f")]
    [DataRow("def f: if . == 0 then true else (. - 1 | f) and true end; 20000 | f")]
    [DataRow("def f: if . == 0 then false else (. - 1 | f) or false end; 20000 | f")]
    [DataRow("def f: if . == 0 then 3 else (. - 1 | f) // 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then {} else {a: (. - 1 | f)} end; 20000 | f | length")]
    [DataRow("def f: if . == 0 then \"\" else \"\\(. - 1 | f)\" end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else reduce (. - 1 | f) as $x (1; . + $x) end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else reduce 1 as $x (.; . - 1 | f) end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else foreach (. - 1 | f) as $x (1; . + $x) end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else last(. - 1 | f) + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else first(. - 1 | f) + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else [limit(1; . - 1 | f)][0] + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else (. - 1 | try f catch 9) + 1 end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else ([.] | .[0] |= (. - 1 | f)) | .[0] end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else [.] | (.[0] = (.[0] - 1 | f)) | .[0] end; 20000 | f")]
    [DataRow("def f($n): if $n == 0 then 0 else f($n - 1) + 1 end; f(20000)")]
    [DataRow("def g($x): $x; def f: if . == 0 then 0 else g(. - 1 | f) end; 20000 | f")]
    [DataRow("def f: if . == 0 then 0 else ([5] | .[1 - 1:(1 | . + 0)] | .[0]) + ([[0]] | .[0][0]) + (. - 1 | f) end; 10 | f")]
    [DataRow("def f: if . == 0 then error(\"deep\") else (. - 1 | f) + 1 end; try (20000 | f) catch .")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; [20000 | f]")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; [20000 | first(f)]")]
    [DataRow("def f: if . == 0 then 1, 2 else (. - 1 | f) + 1 end; try (20000 | f | error) catch .")]
    [DataRow("def f: if . == 0 then ([1] | . as [$a] ?// $a | $a) else (. - 1 | f) | . end; [20000 | f | if . == 1 then error(\"x\") else . end]")]
    [DataRow("label $out | def f: if . == 0 then break $out else (. - 1 | f) + 1 end; 1, (20000 | f), 2")]
    [DataRow("def f: if . == null then . else (.a | f) | . end; reduce range(20000) as $_ (null; {a: .}) | path(f) | length")]
    [DataRow("def f: if .a == null then . else (.a | f) end; reduce range(20000) as $_ (null; {a: .}) | path(f) | length")]
    [DataRow("def f: if . == 0 then 0 else getpath([]) | . - 1 | f end; path(5 | empty), (20000 | f)")]
    [DataRow("[limit(5; def f: 1, (f | . + 1); f)]")]
    [DataRow("[limit(6; def f: (1, 2) | (., f); f)]")]
    [DataRow("def f: if . == 0 then error(\"deep\") else (. - 1 | f) + 1 end; 1, (20000 | f), 2")]
    [DataRow("def f: if . == 0 then input else (. - 1 | f) + 1 end; [20000 | f], try (20000 | f) catch .")]
    [DataRow("def f: if . == 0 then (1 | debug) else (. - 1 | f) + 1 end; first(20000 | f, error(\"not reached\"))")]
    public async Task Recursion_OutsideTailPosition_MatchesJq(string program)
    {
        string? jq = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        if (jq is null)
        {
            Assert.Inconclusive($"jq is not installed: set {UpstreamEnvironment.VariableName("jq")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-jq-recursion-");
        try
        {
            DifferentialCase differentialCase = new(["json"], ["-n", "-c", program])
            {
                StandardInput = Encoding.UTF8.GetBytes("7\n"),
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
