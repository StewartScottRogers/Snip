namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>atan</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqAtanBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, -1, 0.5, 100] | map(atan)", "null", JqMathPlatform.Windows, "[0,0.7853981633974483,-0.7853981633974483,0.4636476090008061,1.5607966601082315]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
