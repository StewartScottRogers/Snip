namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>nextafter</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqNextafterBuiltinTests
{
    [TestMethod]
    [DataRow("[nextafter(1; 2), nextafter(1; 0), nextafter(0; 1), nextafter(0; -1), nextafter(1; 1), nextafter(1; nan), nextafter(1.7976931348623157e308; infinite), nextafter(nan; 1)]", "null", JqMathPlatform.Windows, "[1.0000000000000002,0.9999999999999999,5e-324,-5e-324,1,null,1.7976931348623157e+308,null]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
