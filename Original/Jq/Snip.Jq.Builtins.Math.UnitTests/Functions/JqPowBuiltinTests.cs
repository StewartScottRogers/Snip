namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>pow</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqPowBuiltinTests
{
    [TestMethod]
    [DataRow("[pow(2,3; 4,5)]", "null", JqMathPlatform.Windows, "[16,81,32,243]")]
    [DataRow("pow(\"a\"; \"b\")", "null", JqMathPlatform.Windows, ": string (\"a\") number required")]
    [DataRow("pow(1; [])", "null", JqMathPlatform.Windows, ": array ([]) number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[pow(2; 10), pow(2; 0.5), pow(-8; 1/3), pow(0; -1), pow(10; -2), pow(-2; 3)]", "null", JqMathPlatform.Windows, "[1024,1.4142135623730951,null,1.7976931348623157e+308,0.01,-8]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
