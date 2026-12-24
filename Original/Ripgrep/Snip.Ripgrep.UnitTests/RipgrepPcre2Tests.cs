using System.Text;

namespace Snip.Ripgrep;

/// <summary>Pins what rg 16.0.0 -P prints, and its exit codes, for patterns that .NET reads as something else or not at all (ADR-0034).</summary>
[TestClass]
public sealed class RipgrepPcre2Tests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public RipgrepPcre2Tests() => fixture.Write("a.txt", Encoding.UTF8.GetBytes("Ab s\naa \u00E9\n"));

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("-oP [[:upper:]]+ a.txt", "A\n")]
    [DataRow("-P [[:space:]]s a.txt", "Ab s\n")]
    [DataRow("-P \\Qa\\E a.txt", "aa \u00E9\n")]
    [DataRow("-P (?P<n>a)(?P=n) a.txt", "aa \u00E9\n")]
    [DataRow("-P \\x{e9} a.txt", "aa \u00E9\n")]
    [DataRow("-oP \\pL a.txt", "A\nb\ns\na\na\n\u00E9\n")]
    [DataRow("-P -r <$n> (?P<n>a)(?P=n) a.txt", "<a> \u00E9\n")]
    [DataRow("-oP -e [[:upper:]] -e \\pLs?$ a.txt", "A\ns\n\u00E9\n")]
    public void Run_Pcre2Pattern_PrintsWhatRgFinds(string arguments, string output) =>
        Assert.AreEqual(new RunResult(0, output, string.Empty), fixture.Run(arguments));

    [TestMethod]
    [DataRow(
        "-P (?P<n>a)(?P<n>b) a.txt",
        "rg: PCRE2: error compiling pattern at offset 17: two named subpatterns have the same name (PCRE2_DUPNAMES not set)\n")]
    [DataRow("-oP [[:foo:]] a.txt", "rg: PCRE2: error compiling pattern at offset 11: unknown POSIX class name\n")]
    [DataRow("-P a\\Kb a.txt", "rg: PCRE2: error compiling pattern at offset 4: snip search does not support \\K\n")]
    public void Run_PatternThatIsRefused_GivesTheErrorAndExitCode2(string arguments, string error) =>
        Assert.AreEqual(new RunResult(2, string.Empty, error), fixture.Run(arguments));
}
