namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>fma</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqFmaBuiltinTests
{
    [TestMethod]
    [DataRow("[fma(2; 3; 4), fma(0.1; 10; -1), fma(1e308; 10; -1e308), fma(-1; 0; 0)]", "null", JqMathPlatform.Windows, "[10,5.551115123125783e-17,1.7976931348623157e+308,0]")]
    [DataRow("[fma(1,2; 3,4; 5,6)]", "null", JqMathPlatform.Windows, "[8,11,9,13,9,12,10,14]")]
    [DataRow("fma(\"a\"; \"b\"; \"c\")", "null", JqMathPlatform.Windows, ": string (\"a\") number required")]
    [DataRow("fma(1; \"b\"; \"c\")", "null", JqMathPlatform.Windows, ": string (\"b\") number required")]
    [DataRow("fma(1; 2; {})", "null", JqMathPlatform.Windows, ": object ({}) number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
