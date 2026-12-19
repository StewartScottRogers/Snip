namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>atan2</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqAtan2BuiltinTests
{
    [TestMethod]
    [DataRow("atan2(1; \"b\")", "null", JqMathPlatform.Windows, ": string (\"b\") number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[atan2(0; 1), atan2(1; 0), atan2(1; 1), atan2(-1; -1), atan2(0; -1)]", "null", JqMathPlatform.Windows, "[0,1.5707963267948966,0.7853981633974483,-2.356194490192345,3.141592653589793]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
