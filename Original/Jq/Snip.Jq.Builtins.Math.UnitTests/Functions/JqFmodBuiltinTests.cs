namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>fmod</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqFmodBuiltinTests
{
    [TestMethod]
    [DataRow("[fmod(5; 3), fmod(-5; 3), fmod(5.5; 2), fmod(5; 0), fmod(1; infinite), fmod(-3; 3)]", "null", JqMathPlatform.Windows, "[2,-2,1.5,null,1,-0]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
