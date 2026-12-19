namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>log2</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqLog2BuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2, 8, 1024, 0.5, 3, 0] | map(log2)", "null", JqMathPlatform.Windows, "[0,1,3,10,-1,1.584962500721156,-1.7976931348623157e+308]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
