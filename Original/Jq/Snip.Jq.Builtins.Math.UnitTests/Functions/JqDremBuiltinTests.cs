namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>drem</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqDremBuiltinTests
{
    [TestMethod]
    [DataRow("[drem(5; 3), drem(-5; 3), drem(5; 2), drem(5; 0), drem(1; infinite)]", "null", JqMathPlatform.Linux, "[-1,1,1,null,1]")]
    [DataRow("drem(\"a\"; 1)", "null", JqMathPlatform.Windows, ": Error: drem/2 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
