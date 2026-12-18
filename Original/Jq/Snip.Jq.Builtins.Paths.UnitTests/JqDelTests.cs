namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>del(f)</c>, a builtin.jq definition over <c>delpaths</c>. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqDelTests
{
    [TestMethod]
    [DataRow("del(.a, .b[0])", "{\"a\":1,\"b\":[1,2],\"c\":3}", "{\"b\":[2],\"c\":3}")]
    [DataRow("del(.[1,2])", "[1,2,3,4]", "[1,4]")]
    [DataRow("del(.[] | select(. > 2))", "[1,3,2,4]", "[1,2]")]
    [DataRow("del(.)", "{\"a\":1}", "null")]
    [DataRow("del(.a[])", "{\"a\":[1,2]}", "{\"a\":[]}")]
    [DataRow("del(empty)", "{\"a\":1}", "{\"a\":1}")]
    [DataRow("del(.[0], .[0])", "[1,2]", "[2]")]
    [DataRow("del(.a, .a.b)", "{\"a\":{\"b\":1}}", "{}")]
    [DataRow("del(.a)", "5", "jq: error (at <stdin>:0): Cannot index number with string (\"a\")")]
    [DataRow("del(.[0])", "{\"a\":1}", "jq: error (at <stdin>:0): Cannot index object with number (0)")]
    [DataRow("del(1)", "{\"a\":1}", "jq: error (at <stdin>:0): Invalid path expression with result 1")]
    [DataRow("path(del(.a))", "{\"a\":1}", "jq: error (at <stdin>:0): Invalid path expression with result {}")]
    [DataRow("del(.a;.b)", "1", "jq: error: del/2 is not defined at <top-level>, line 1, column 1:\n    del(.a;.b)\n    ^^^\njq: 1 compile error\n")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
