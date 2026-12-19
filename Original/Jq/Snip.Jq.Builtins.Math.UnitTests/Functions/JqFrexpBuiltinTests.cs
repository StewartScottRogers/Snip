namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>frexp</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqFrexpBuiltinTests
{
    [TestMethod]
    [DataRow("[1.5, -3.5, 0, 1e300, -2, 5e-324, nan, infinite] | map(frexp)", "null", JqMathPlatform.Windows, "[[0.75,1],[-0.875,2],[0,0],[0.7466108948025751,997],[-0.5,2],[0.5,-1073],[null,-1],[1.7976931348623157e+308,-1]]")]
    [DataRow("[1.5, nan, infinite] | map(frexp)", "null", JqMathPlatform.Linux, "[[0.75,1],[null,0],[1.7976931348623157e+308,0]]")]
    [DataRow("frexp", "null", JqMathPlatform.Windows, ": null (null) number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
