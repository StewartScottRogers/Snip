namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>acosh</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqAcoshBuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[1, 2, 10, 0.5] | map(acosh)", "null", JqMathPlatform.Windows, "[0,1.3169578969248166,2.993222846126381,null]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
