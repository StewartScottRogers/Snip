namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>tan</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqTanBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, 0.5, 0.7853981633974483, 100] | map(tan)", "null", JqMathPlatform.Windows, "[0,1.5574077246549023,0.5463024898437905,0.9999999999999999,-0.5872139151569291]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
