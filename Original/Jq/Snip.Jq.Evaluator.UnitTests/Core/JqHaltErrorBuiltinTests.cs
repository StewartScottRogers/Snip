using Snip.Jq.Evaluator.Core;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>halt_error(code)</c>, with the exit codes jq-1.8.2's Windows build returns (measured with PowerShell's
/// <c>$LASTEXITCODE</c>; Linux and macOS keep the low 8 bits of the same code) and the stderr text it writes.
/// </summary>
[TestClass]
public sealed class JqHaltErrorBuiltinTests
{
    [TestMethod]
    [DataRow("\"x\" | halt_error(1)", "x", 1)]
    [DataRow("1 | halt_error(0)", "1\n", 0)]
    [DataRow("null | halt_error(3)", "", 3)]
    [DataRow("\"x\" | halt_error(1.7)", "x", 1)]
    [DataRow("\"x\" | halt_error(256)", "x", 256)]
    [DataRow("\"x\" | halt_error(-1)", "x", 0)]
    [DataRow("\"x\" | halt_error(-300)", "x", 0)]
    [DataRow("\"x\" | halt_error(1e10)", "x", 0)]
    [DataRow("\"x\" | halt_error(nan)", "x", 0)]
    [DataRow("try halt_error(2) catch \"caught\"", "", 2)]
    public void Invoke_Code_StopsWithJqsExitCode(string program, string expectedStderr, int expectedExitCode)
    {
        (_, int exitCode, string stderr) = HaltRunner.Run(program);

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.AreEqual(expectedStderr, stderr);
    }

    [TestMethod]
    [DataRow("halt_error(\"a\")", "null", ": null (null) halt_error/1: number required")]
    [DataRow("halt_error({})", "\"x\"", ": string (\"x\") halt_error/1: number required")]
    public void Invoke_CodeNotANumber_IsAJqError(string program, string input, string expected)
    {
        string actual = CoreProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow(300.0, 300)]
    [DataRow(2147483647.0, 2147483647)]
    [DataRow(2147483648.0, 0)]
    [DataRow(double.PositiveInfinity, 0)]
    public void ExitCode_Number_TruncatesAsC(double code, int expected)
    {
        int actual = JqHaltErrorBuiltin.ExitCode(code);

        Assert.AreEqual(expected, actual);
    }
}
