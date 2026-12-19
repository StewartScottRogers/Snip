namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>cos</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqCosBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, 0.5, 3.141592653589793, 100] | map(cos)", "null", JqMathPlatform.Windows, "[1,0.5403023058681398,0.8775825618903728,-1,0.8623188722876839]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
