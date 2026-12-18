namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>j0</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqJ0BuiltinTests
{
    [TestMethod]
    [DataRow("[0, 0.5] | map(j0)", "null", JqMathPlatform.Windows, "[1,0.9384698072408129]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2, 5, 10, -3, 0.25, 0.1] | map(j0)", "null", JqMathPlatform.Windows, "[0.7651976865579665,0.22389077914123562,-0.17759677131433851,-0.24593576445134827,-0.26005195490193345,0.9844359292958528,0.9975015620660401]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
