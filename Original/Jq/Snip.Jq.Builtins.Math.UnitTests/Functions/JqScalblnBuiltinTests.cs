namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>scalbln</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqScalblnBuiltinTests
{
    [TestMethod]
    [DataRow("[scalbln(1; 2), scalbln(3; -1), scalbln(1; 1.9), scalbln(1; 1e10), scalbln(1; -1e10), scalbln(1; nan)]", "null", JqMathPlatform.Linux, "[4,1.5,2,1.7976931348623157e+308,0,0]")]
    [DataRow("[scalbln(1; 2), scalbln(3; -1), scalbln(1; 1.9), scalbln(1; 1e10), scalbln(1; -1e10), scalbln(1; nan)]", "null", JqMathPlatform.Windows, "[4,1.5,2,0,0,0]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
