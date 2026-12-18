namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>tgamma</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqTgammaBuiltinTests
{
    [TestMethod]
    [DataRow("[1, 2, 5, 0.5, 172, 0, -1] | map(tgamma)", "null", JqMathPlatform.Windows, "[1,1,24,1.772453850905516,1.7976931348623157e+308,1.7976931348623157e+308,null]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[10, 171, -0.5] | map(tgamma)", "null", JqMathPlatform.Windows, "[362880.00000000006,7.257415615307997e+306,-3.544907701811032]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
