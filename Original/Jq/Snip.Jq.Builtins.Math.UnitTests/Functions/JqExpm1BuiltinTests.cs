namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>expm1</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqExpm1BuiltinTests
{
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[0, 1e-10, 1, -1, 0.5, 1000, -1000] | map(expm1)", "null", JqMathPlatform.Windows, "[0,1.00000000005e-10,1.718281828459045,-0.6321205588285577,0.6487212707001282,1.7976931348623157e+308,-1]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
