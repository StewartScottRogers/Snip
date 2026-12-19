namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>nearbyint</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqNearbyintBuiltinTests
{
    [TestMethod]
    [DataRow("[2.5, 3.5, -2.5, -0.5, 0.4, 1e300] | map(nearbyint)", "null", JqMathPlatform.Windows, "[2,4,-2,-0,0,1e+300]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
