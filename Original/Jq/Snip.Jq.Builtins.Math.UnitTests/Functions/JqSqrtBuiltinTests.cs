namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>sqrt</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqSqrtBuiltinTests
{
    [TestMethod]
    [DataRow("[0, 4, 2, 0.25, -1, 1e300] | map(sqrt)", "null", JqMathPlatform.Windows, "[0,2,1.4142135623730951,0.5,null,1e+150]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
