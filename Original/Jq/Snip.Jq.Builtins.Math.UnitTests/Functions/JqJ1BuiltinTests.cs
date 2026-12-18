namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>j1</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqJ1BuiltinTests
{
    [TestMethod]
    [DataRow("[0, 0.25, 0.1] | map(j1)", "null", JqMathPlatform.Windows, "[0,0.12402597732272692,0.049937526036242]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2, 5, 10, -3, 0.5] | map(j1)", "null", JqMathPlatform.Windows, "[0.44005058574493355,0.5767248077568734,-0.3275791375914655,0.04347274616886142,-0.33905895852593654,0.24226845767487387]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
