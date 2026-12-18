namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>log1p</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqLog1pBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1e-10, 1, -1, -2, 0.5, 1000] | map(log1p)", "null", JqMathPlatform.Windows, "[0,9.999999999500001e-11,0.6931471805599453,-1.7976931348623157e+308,null,0.4054651081081644,6.90875477931522]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
