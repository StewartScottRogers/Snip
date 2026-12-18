namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>ldexp</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqLdexpBuiltinTests
{
    [TestMethod]
    [DataRow("[ldexp(1; 2), ldexp(3; -1), ldexp(1; 1.9), ldexp(1; 1e10), ldexp(1; -1e10), ldexp(1; nan), ldexp(3; 2147483647), ldexp(3; -2.9)]", "null", JqMathPlatform.Windows, "[4,1.5,2,0,0,0,1.7976931348623157e+308,0.75]")]
    [DataRow("ldexp(\"a\"; 1)", "null", JqMathPlatform.Windows, ": string (\"a\") number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
