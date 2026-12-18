namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>cosh</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqCoshBuiltinTests
{
    [TestMethod]
    [DataRow("[0, 1, -1, 0.5] | map(cosh)", "null", JqMathPlatform.Windows, "[1,1.5430806348152437,1.5430806348152437,1.1276259652063807]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[10] | map(cosh)", "null", JqMathPlatform.Windows, "[11013.232920103323]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
