namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>cbrt</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqCbrtBuiltinTests
{
    [TestMethod]
    [DataRow("[0, 8, -64] | map(cbrt)", "null", JqMathPlatform.Windows, "[0,2,-4]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[27, 2, 0.001] | map(cbrt)", "null", JqMathPlatform.Windows, "[3,1.259921049894873,0.09999999999999999]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
