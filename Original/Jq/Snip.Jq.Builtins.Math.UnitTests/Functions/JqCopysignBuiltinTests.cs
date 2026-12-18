namespace Snip.Jq.Builtins.Math.UnitTests.Functions;

/// <summary>
/// <c>copysign</c>. Answers measured from the pinned jq-1.8.2 binaries (<c>jq -c PROGRAM</c>; an error is what follows
/// <c>jq: error (at &lt;stdin&gt;:0)</c>): jq-windows-amd64 for the Windows platform, jq-linux-amd64 for Linux.
/// </summary>
[TestClass]
public sealed class JqCopysignBuiltinTests
{
    [TestMethod]
    [DataRow("[copysign(1; -2), copysign(-3; 4), copysign(0; -1)]", "null", JqMathPlatform.Windows, "[-1,3,-0]")]
    public void Invoke_Program_MatchesJq(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }

    // The sign of infinite * 0 is the processor's default not-a-number: negative on x86-64, positive on arm64 (macOS).
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("[copysign(1; -2), copysign(-3; 4), copysign(0; -1), copysign(-3; infinite * 0)]", "null", JqMathPlatform.Windows, "[-1,3,-0,-3]")]
    public void Invoke_ProgramOnWindows_MatchesJqWindows(string program, string input, JqMathPlatform platform, string expected)
    {
        string actual = MathProgramRunner.Run(program, input, platform);

        Assert.AreEqual(expected, actual);
    }
}
