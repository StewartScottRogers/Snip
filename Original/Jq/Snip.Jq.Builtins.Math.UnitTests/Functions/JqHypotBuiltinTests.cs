namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>hypot</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqHypotBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[hypot(3; 4), hypot(5; 12), hypot(1; 1), hypot(0; 0), hypot(1e300; 1e300), hypot(infinite; nan)]", "null", JqMathPlatform.Windows, "[5,13,1.4142135623730951,0,1.4142135623730952e+300,1.7976931348623157e+308]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
