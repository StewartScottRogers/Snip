namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>abs</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqAbsBuiltinTests
{
    [TestMethod]
    [DataRow("map(abs)", "[-1.10, 1.10, -5, 0, \"abc\", [], {}, -100000000000000000001, -0.5]", JqMathPlatform.Windows, "[1.10,1.10,5,0,\"abc\",[],{},100000000000000000001,0.5]")]
    [DataRow("[nan, -1 * 2] | map(abs)", "null", JqMathPlatform.Windows, "[null,2]")]
    [DataRow("abs", "null", JqMathPlatform.Windows, ": null (null) cannot be negated")]
    [DataRow("abs", "true", JqMathPlatform.Windows, ": boolean (true) cannot be negated")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
