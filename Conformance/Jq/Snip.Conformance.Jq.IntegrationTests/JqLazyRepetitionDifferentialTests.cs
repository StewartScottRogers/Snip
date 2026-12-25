using System.Text;

namespace Snip.Conformance.Jq;

/// <summary>
/// Compares <c>snip json</c> with the pinned jq-1.8.2 on lazy repetitions of what can match no text, in which .NET's regular expressions
/// lose count unless they are written another way (ADR-0449), in every builtin that takes a pattern.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class JqLazyRepetitionDifferentialTests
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
        "(?>(?:-*)+?-)x", "(?:(?:a?)+?b|c)", "(-{0,2}?)+?[ab]??|-{0,2}x?[^a]*", "(?:.+)+?(a?|)*?-\\1", "c(?:a?)+?(?=a{0,2}[ab]|(?:b{0,2}?a+?)??)|a",
        "(|(|-)*?)+?a+b|c+b??b", "a|((b?)+?\\b)", "(?:(?:(?:(?:(-+c?)+?)?)+?)+?)*|b", "(a)(?:\\1?)+?b", "(?<n>a)(?:\\k<n>|x)*?b", "(?:a|b|)*?b", "(?:(?:ab)+?){1,2}?$",
        "(?<=(?:-)??)(?:|b)+?c", "(?:a?+b??)*?c", "((?:x|)+?)*(?:x|)*?|", "(?:(?=a)a?|\\bb)??-", "(b+?)+?c|(?>a??)*?-"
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
    public async Task RegexBuiltins_LazyRepetitionOfWhatMayBeEmpty_MatchesJq(string flags)
    {
        string? jq = UpstreamEnvironment.Find("jq", Environment.GetEnvironmentVariable);
        if (jq is null)
        {
            Assert.Inconclusive($"jq is not installed: set {UpstreamEnvironment.VariableName("jq")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-jq-lazy-");
        try
        {
            DifferentialCase differentialCase = new(["json"], ["-c", Program])
            {
                StandardInput = Encoding.UTF8.GetBytes($"""["{flags}", [{Patterns}], ["ab---cd", "aab--bc", "abcabc", "-a-b", "éb?", ""]]"""),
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
