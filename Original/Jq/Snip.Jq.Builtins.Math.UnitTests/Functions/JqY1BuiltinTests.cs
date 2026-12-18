namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>y1</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqY1BuiltinTests
{
    [TestMethod]
    [DataRow("[1, 0, -1] | map(y1)", "null", JqMathPlatform.Windows, "[-0.7812128213002887,-1.7976931348623157e+308,null]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[2, 5, 10, 0.5] | map(y1)", "null", JqMathPlatform.Windows, "[-0.10703243154093753,0.14786314339122675,0.2490154242069539,-1.471472392670243]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
