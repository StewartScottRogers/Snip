namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>remainder</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqRemainderBuiltinTests
{
    [TestMethod]
    [DataRow("[remainder(5; 3), remainder(-5; 3), remainder(5; 2), remainder(7; 2), remainder(5; 0), remainder(1; infinite), remainder(infinite; 1), remainder(-3; 3), remainder(3; -3)]", "null", JqMathPlatform.Windows, "[-1,1,1,-1,null,1,null,-0,0]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
