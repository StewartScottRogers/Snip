namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>exp10</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqExp10BuiltinTests
{
    [TestMethod]
    [DataRow("exp10", "\"x\"", JqMathPlatform.Linux, ": string (\"x\") number required")]
    [DataRow("[1, 2] | map(exp10)", "null", JqMathPlatform.Windows, ": Error: exp10/0 not found at build time")]
    [DataRow("exp10", "\"x\"", JqMathPlatform.Windows, ": Error: exp10/0 not found at build time")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    // jq-linux-amd64's answers, which the Universal C Runtime gives too; libSystem differs in the last digit (ADR-0149).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    [DataRow("[1, 2, 0.5, -1, 0, 308, 309, -324] | map(exp10)", "null", JqMathPlatform.Linux, "[10,100,3.1622776601683795,0.1,1,1e+308,1.7976931348623157e+308,0]")]
    public void Invoke_ProgramOnWindowsOrLinux_MatchesJqLinux(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
