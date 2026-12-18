namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>paths</c> and <c>paths(node_filter)</c>, builtin.jq definitions. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqPathsTests
{
    [TestMethod]
    [DataRow("[paths]", "{\"a\":[1,{\"b\":2}],\"c\":null}", "[[\"a\"],[\"a\",0],[\"a\",1],[\"a\",1,\"b\"],[\"c\"]]")]
    [DataRow("[paths]", "[[1,[2]],{\"a\":null}]", "[[0],[0,0],[0,1],[0,1,0],[1],[1,\"a\"]]")]
    [DataRow("[paths]", "5", "[]")]
    [DataRow("[paths]", "null", "[]")]
    [DataRow("[paths(type == \"number\")]", "[[1,[2]],{\"a\":null}]", "[[0,0],[0,1,0]]")]
    [DataRow("[paths(. == null)]", "{\"a\":null,\"b\":{\"c\":null}}", "[[\"a\"],[\"b\",\"c\"]]")]
    [DataRow("[paths(error(\"x\"))]", "[1]", "jq: error (at <stdin>:0): x")]
    [DataRow("[path(paths)]", "[1]", "jq: error (at <stdin>:0): Invalid path expression with result [0]")]
    [DataRow("[path(paths(type==\"number\"))]", "[1]", "jq: error (at <stdin>:0): Invalid path expression with result [0]")]
    [DataRow("paths(1;2)", "1", "jq: error: paths/2 is not defined at <top-level>, line 1, column 1:\n    paths(1;2)\n    ^^^^^\njq: 1 compile error\n")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
