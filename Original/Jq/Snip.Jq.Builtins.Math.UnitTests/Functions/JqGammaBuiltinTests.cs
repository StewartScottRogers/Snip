namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>gamma</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqGammaBuiltinTests
{
    [TestMethod]
    [DataRow("[1, 2, 5] | map(gamma)", "null", JqMathPlatform.MacOS, "[1,1,24]")]
    [DataRow("[1, 2, 5] | map(gamma)", "null", JqMathPlatform.Windows, ": Error: gamma/0 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    // jq-linux-amd64's answers, which the Universal C Runtime gives too; libSystem differs in the last digit (ADR-0149).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("[1, 2, 3, 0, -1, -0.5] | map(gamma)", "null", JqMathPlatform.Linux, "[0,0,0.6931471805599453,1.7976931348623157e+308,1.7976931348623157e+308,1.2655121234846454]")]
    public void Invoke_ProgramOnWindowsOrLinux_MatchesJqLinux(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
