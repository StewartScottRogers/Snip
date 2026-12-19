namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>have_decnum and have_literal_numbers</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqHaveDecnumBuiltinTests
{
    [TestMethod]
    [DataRow("[have_decnum, have_literal_numbers]", "null", JqMathPlatform.Windows, "[true,true]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
