namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>yn</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqYnBuiltinTests
{
    [TestMethod]
    [DataRow("yn(1; \"b\")", "null", JqMathPlatform.Windows, ": string (\"b\") number required")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[yn(0; 2), yn(1; 1), yn(2; 1), yn(-2; 2)]", "null", JqMathPlatform.Windows, "[0.5103756726497451,-0.7812128213002887,-1.6506826068162543,-0.6174081041906827]")]
    [DataRow("[yn(3; 2.5), yn(-1; 2), yn(2; 0)]", "null", JqMathPlatform.Windows, "[-0.756055496753671,0.10703243154093753,null]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
