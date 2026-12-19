namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>exp2</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqExp2BuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, 10, -1, 0.5, 1024, -1075] | map(exp2)", "null", JqMathPlatform.Windows, "[1,2,1024,0.5,1.4142135623730951,1.7976931348623157e+308,0]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
