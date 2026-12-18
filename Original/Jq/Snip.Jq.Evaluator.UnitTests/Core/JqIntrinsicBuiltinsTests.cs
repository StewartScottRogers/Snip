namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// The C and bytecoded builtins the engine runs itself (<c>empty</c>, <c>error</c>, <c>input</c>, <c>getpath</c>),
/// measured from jq-1.8.2 with <c>-n</c> and no further input.
/// </summary>
[TestClass]
public sealed class JqIntrinsicBuiltinsTests
{
    [TestMethod]
    [DataRow("[1, empty, 2]", "[1,2]")]
    [DataRow("1 | error", " (not a string): 1")]
    [DataRow("{\"a\":1} | error", " (not a string): {\"a\":1}")]
    [DataRow("error(null)", " (not a string): null")]
    [DataRow("try error catch .", "null")]
    [DataRow("error(\"x\\(1)\")", ": x1")]
    [DataRow("input", ": break")]
    [DataRow("try input catch .", "\"break\"")]
    [DataRow("[inputs]", "[]")]
    [DataRow("{\"a\":{\"b\":1}} | getpath([\"a\",\"b\"]), getpath([\"x\",\"y\"]), [getpath([\"a\"],[\"a\",\"b\"])]", "1\nnull\n[{\"b\":1},1]")]
    [DataRow("1 | getpath([\"a\"])", ": Cannot index number with string (\"a\")")]
    [DataRow("{\"a\":1} | getpath(\"a\")", ": Path must be specified as an array")]
    [DataRow("null | getpath([\"a\",0,\"b\"])", "null")]
    public void Intrinsics_NoInputs_MatchJq(string program, string expected)
    {
        string actual = CoreProgramRunner.Run(program);

        Assert.AreEqual(expected, actual);
    }
}
