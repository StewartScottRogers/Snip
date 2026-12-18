namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>delpaths(paths)</c>. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqDelPathsBuiltinTests
{
    [TestMethod]
    [DataRow("delpaths([[\"a\"],[\"b\",0]])", "{\"a\":1,\"b\":[1,2],\"c\":3}", "{\"b\":[2],\"c\":3}")]
    [DataRow("delpaths([[]])", "{\"a\":1}", "null")]
    [DataRow("delpaths([])", "{\"a\":1}", "{\"a\":1}")]
    [DataRow("delpaths([[0],[2],[-1]])", "[1,2,3,4,5]", "[2,4]")]
    [DataRow("delpaths([[\"x\",\"y\"]])", "{\"a\":1}", "{\"a\":1}")]
    [DataRow("delpaths([[{\"start\":1,\"end\":3}]])", "[1,2,3,4]", "[1,4]")]
    [DataRow("delpaths([[\"a\"]])", "null", "null")]
    [DataRow("delpaths([\"a\"])", "{\"a\":1}", "jq: error (at <stdin>:0): Path must be specified as array, not string")]
    [DataRow("delpaths(\"a\")", "{\"a\":1}", "jq: error (at <stdin>:0): Paths must be specified as an array")]
    [DataRow("delpaths([[\"a\"]])", "5", "jq: error (at <stdin>:0): Cannot delete fields from number")]
    [DataRow("delpaths([[0]])", "{\"a\":1}", "jq: error (at <stdin>:0): Cannot delete number field of object")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
