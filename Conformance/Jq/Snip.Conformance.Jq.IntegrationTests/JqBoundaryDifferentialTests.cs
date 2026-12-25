using System.Text;

namespace Snip.Conformance.Jq;

/// <summary>
/// Compares <c>snip json</c> with the pinned jq-1.8.2 on repetitions before a word boundary, from which .NET's regular expressions do not always give
/// back a character (ADR-0441), in every builtin that takes a pattern.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class JqBoundaryDifferentialTests
{
    // Every pattern over every text with one set of flags; an error is a line of its own.
    private const string Program = """
        def t(f): try [f] catch ("E:" + tostring);
        .[0] as $flags | .[1][] as $re | .[2][] as $s | $s | [$re,
          t(match($re; $flags + "g") | [.offset, .length, .string, (.captures | map([.offset, .length, .string, .name]))]),
          t(match($re; $flags) | .offset), t(test($re; $flags)), t(capture($re; $flags)), t(scan($re; $flags)), t(split($re; $flags)),
          t(splits($re; $flags)), t(sub($re; "<\(.n)>"; $flags)), t(gsub($re; "<\(.n)>"; $flags))]
        """;

    private const string Patterns = """
        "[^a-z]+\\b-", "[^a-z]+?\\b-", "[^0-9]+\\b ", "\\W+\\B", "\\D+\\B.", "-+\\B", "[-]{1,3}?\\B", "(?:-|)-\\B", "\\x2D+\\B", "[[:^alpha:]]+\\b-", "[^k]+\\b-",
        "(?<n>[^a-z]+)\\b(-)", "(?<n>[^a-z])+\\b-", "(?<=[^a-z]\\b)-+\\B", "(?<!\\W\\B)-+\\B", "(?>[^a-z]+)\\b-", "[^a-z]++\\b-", "(?>-+)\\B", "-++\\B", "(?:-+)+\\B|x",
        "(-)?[^a-z]+\\b(?(1)-|.)", "(\\W)[^0-9]+\\B\\1", "(?i)[^K]+\\b-", " ?[^a-z] + \\b - # end"
        """;

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("")]
    [DataRow("g")]
    [DataRow("i")]
    [DataRow("x")]
    [DataRow("n")]
    [DataRow("s")]
    [DataRow("l")]
    [DataRow("gixnsl")]
    public async Task RegexBuiltins_RepetitionBeforeABoundary_MatchesJq(string flags)
    {
        string? jq = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        if (jq is null)
        {
            Assert.Inconclusive($"jq is not installed: set {UpstreamEnvironment.VariableName("jq")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-jq-boundary-");
        try
        {
            DifferentialCase differentialCase = new(["json"], ["-c", Program])
            {
                StandardInput = Encoding.UTF8.GetBytes($"""["{flags}", [{Patterns}], ["aa 12-x, ab--cd", "--- ,,x .. --", "ab---cd", "K-k 1--", ""]]"""),
                Environment = new Dictionary<string, string?> { ["JQ_COLORS"] = null, ["NO_COLOR"] = null, ["HOME"] = "nohome" },
            };
            DifferentialOutcome outcome = await new DifferentialHarness(new ChildProcessRunner(), jq, SnipExecutablePath)
                .RunAsync(differentialCase, new FixtureTreeBuilder(), Path.Combine(temporary.FullName, "fixture"), TestContext.CancellationToken);

            Assert.IsTrue(outcome.IsMatch, outcome.DifferenceReport);
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }
}
