using Snip.Jq.Evaluator.Core;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// <c>halt_error(code)</c>: the code it halts with, sign kept, and the stderr text. The codes are what jq-1.8.2's Windows
/// build shows through its exit codes with and without <c>-e</c>.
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
    [DataRow("\"x\" | halt_error(-1)", "x", -1)]
    [DataRow("\"x\" | halt_error(-300)", "x", -300)]
    [DataRow("\"x\" | halt_error(1e10)", "x", int.MinValue)]
    [DataRow("\"x\" | halt_error(nan)", "x", int.MinValue)]
    [DataRow("try halt_error(2) catch \"caught\"", "", 2)]
    public void Invoke_Code_StopsWithItTruncated(string program, string expectedStderr, int expectedCode)
    {
        (_, int code, string stderr) = HaltRunner.Run(program);

        Assert.AreEqual(expectedCode, code);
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
    [DataRow(2147483648.0, int.MinValue)]
    [DataRow(-0.9, 0)]
    [DataRow(-1.7, -1)]
    [DataRow(-2147483648.9, int.MinValue)]
    [DataRow(-2147483649.0, int.MinValue)]
    [DataRow(double.NaN, int.MinValue)]
    [DataRow(double.NegativeInfinity, int.MinValue)]
    [DataRow(double.PositiveInfinity, int.MinValue)]
    public void TruncateToInteger_Number_TruncatesAsC(double code, int expected)
    {
        int actual = JqHaltErrorBuiltin.TruncateToInteger(code);

        Assert.AreEqual(expected, actual);
    }
}
