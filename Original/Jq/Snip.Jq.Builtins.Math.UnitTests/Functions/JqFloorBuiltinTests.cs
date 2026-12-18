namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>floor</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqFloorBuiltinTests
{
    [TestMethod]
    [DataRow("[1.5, -1.5, 2, -0.5, 1e300] | map(floor)", "null", JqMathPlatform.Windows, "[1,-2,2,-1,1e+300]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
