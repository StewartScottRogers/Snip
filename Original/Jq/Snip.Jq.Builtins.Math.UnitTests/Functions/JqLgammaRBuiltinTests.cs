namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>lgamma_r</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqLgammaRBuiltinTests
{
    [TestMethod]
    [DataRow("[-5, -0.5, -2.5, -1.5, -0.25, -1e-300, 0 * -1, 0, nan, -infinite, -1e300] | map(lgamma_r[1])", "null", JqMathPlatform.Linux, "[1,-1,-1,1,-1,-1,-1,1,1,1,1]")]
    [DataRow("[1] | map(lgamma_r)", "null", JqMathPlatform.Windows, ": Error: lgamma_r/0 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    // jq-linux-amd64's answers, which the Universal C Runtime gives too; libSystem differs in the last digit (ADR-0149).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("[1, 2, 3, 0.5, -0.5, -1] | map(lgamma_r)", "null", JqMathPlatform.Linux, "[[0,1],[0,1],[0.6931471805599453,1],[0.5723649429247001,1],[1.2655121234846454,-1],[1.7976931348623157e+308,1]]")]
    public void Invoke_ProgramOnWindowsOrLinux_MatchesJqLinux(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
