namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>erfc</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqErfcBuiltinTests
{
    [TestMethod]
    [DataRow("[0, -1, 30, 0.01, 0.25] | map(erfc)", "null", JqMathPlatform.Windows, "[1,1.842700792949715,0,0.9887165844441503,0.7236736098317631]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0.5, 1, 3] | map(erfc)", "null", JqMathPlatform.Windows, "[0.4795001221869534,0.1572992070502851,2.209049699858544e-05]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
