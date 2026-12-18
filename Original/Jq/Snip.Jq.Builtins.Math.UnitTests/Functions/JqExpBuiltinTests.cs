namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>exp</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqExpBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, -1, 0.5, 710, -1000] | map(exp)", "null", JqMathPlatform.Windows, "[1,2.718281828459045,0.36787944117144233,1.6487212707001282,1.7976931348623157e+308,0]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
