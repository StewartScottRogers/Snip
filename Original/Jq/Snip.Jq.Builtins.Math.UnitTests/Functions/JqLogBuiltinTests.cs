namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>log</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqLogBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2.718281828459045, 10, 0, -1, 0.5] | map(log)", "null", JqMathPlatform.Windows, "[0,1,2.302585092994046,-1.7976931348623157e+308,null,-0.6931471805599453]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
