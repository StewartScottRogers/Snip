namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>significand</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqSignificandBuiltinTests
{
    [TestMethod]
    [DataRow("[0, 5e-324, -3, 10, 0.75, 1e-310, 1e300, infinite, nan] | map(significand)", "null", JqMathPlatform.Linux, "[0,1,-1.5,1.25,1.5,1.1505236063118787,1.4932217896051503,1.7976931348623157e+308,null]")]
    [DataRow("[0] | map(significand)", "null", JqMathPlatform.Windows, ": Error: significand/0 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
