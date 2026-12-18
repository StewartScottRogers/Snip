namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>jn</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqJnBuiltinTests
{
    [TestMethod]
    [DataRow("[jn(0; 0.5), jn(1; 0.25), jn(5; 0), jn(2; 0), jn(1.9; 0.25)]", "null", JqMathPlatform.Windows, "[0.9384698072408129,0.12402597732272692,0,0,0.12402597732272692]")]
    [DataRow("jn(\"a\"; 2)", "null", JqMathPlatform.Windows, ": string (\"a\") number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[jn(1; 1), jn(2; 1), jn(3; 2.5), jn(-2; 1), jn(2.9; 5), jn(nan; 2)]", "null", JqMathPlatform.Windows, "[0.44005058574493355,0.11490348493190047,0.2166003910391131,0.11490348493190047,0.04656511627775231,null]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
