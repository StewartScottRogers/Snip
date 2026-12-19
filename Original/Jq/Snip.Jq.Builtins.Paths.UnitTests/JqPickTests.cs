namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>pick(pathexps)</c>, a builtin.jq definition. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqPickTests
{
    [TestMethod]
    [DataRow("pick(.a, .b.c, .x)", "{\"a\":1,\"b\":{\"c\":2,\"d\":3},\"e\":4}", "{\"a\":1,\"b\":{\"c\":2},\"x\":null}")]
    [DataRow("pick(.[2])", "[1,2,3,4]", "[null,null,3]")]
    [DataRow("pick(first(.a,.b))", "{\"a\":1,\"b\":2}", "{\"a\":1}")]
    [DataRow("pick(.a)", "null", "{\"a\":null}")]
    [DataRow("pick(empty)", "{\"a\":1}", "null")]
    [DataRow("pick(.[1:2])", "[1,2,3]", "[2]")]
    [DataRow("pick(.[-1])", "[1,2,3,4]", "jq: error (at <stdin>:0): Out of bounds negative array index")]
    [DataRow("pick(.a)", "5", "jq: error (at <stdin>:0): Cannot index number with string (\"a\")")]
    [DataRow("pick(1)", "{\"a\":1}", "jq: error (at <stdin>:0): Invalid path expression with result 1")]
    [DataRow("[path(pick(.a))]", "{\"a\":1}", "jq: error (at <stdin>:0): Invalid path expression with result {\"a\":1}")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
