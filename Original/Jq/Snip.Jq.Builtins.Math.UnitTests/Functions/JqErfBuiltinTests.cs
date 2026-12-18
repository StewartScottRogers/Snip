namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>erf</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqErfBuiltinTests
{
    [TestMethod]
    [DataRow("[0, 0.5, 1, -1, 3, 10] | map(erf)", "null", JqMathPlatform.Windows, "[0,0.5204998778130465,0.8427007929497149,-0.8427007929497149,0.9999779095030014,1]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0.01] | map(erf)", "null", JqMathPlatform.Windows, "[0.01128341555584962]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
