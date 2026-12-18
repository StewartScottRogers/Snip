namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>y0</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqY0BuiltinTests
{
    [TestMethod]
    [DataRow("[2, 0, -1, 0.5] | map(y0)", "null", JqMathPlatform.Windows, "[0.5103756726497451,-1.7976931348623157e+308,null,-0.44451873350670656]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 5, 10] | map(y0)", "null", JqMathPlatform.Windows, "[0.08825696421567694,-0.30851762524903503,0.0556711672835996]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
