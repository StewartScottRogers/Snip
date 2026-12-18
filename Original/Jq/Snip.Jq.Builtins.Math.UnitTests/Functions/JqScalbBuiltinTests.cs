namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>scalb</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqScalbBuiltinTests
{
    [TestMethod]
    [DataRow("[scalb(1; 2), scalb(3; -1), scalb(1; 2.5), scalb(1; 1e10), scalb(1; -1e10), scalb(0; -infinite), scalb(2; -infinite), scalb(0; infinite), scalb(3; nan), scalb(nan; 1)]", "null", JqMathPlatform.Linux, "[4,1.5,null,1.7976931348623157e+308,0,0,0,null,null,null]")]
    [DataRow("scalb(1; 2)", "null", JqMathPlatform.Windows, ": Error: scalb/2 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
