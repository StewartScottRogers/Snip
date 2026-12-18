namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>sin</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqSinBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1, 0.5, 3.141592653589793, 100] | map(sin)", "null", JqMathPlatform.Windows, "[0,0.8414709848078965,0.479425538604203,1.2246467991473532e-16,-0.5063656411097588]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
