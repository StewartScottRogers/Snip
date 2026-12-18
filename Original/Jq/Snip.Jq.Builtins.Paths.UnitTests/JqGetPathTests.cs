namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>getpath(path)</c>, an engine intrinsic, with the path builtins registered; jq-1.8.2 has no <c>getpath/2</c>. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqGetPathTests
{
    [TestMethod]
    [DataRow("getpath([\"a\",\"b\"])", "null", "null")]
    [DataRow("[getpath([\"a\"],[\"b\"])]", "{\"a\":1,\"b\":2}", "[1,2]")]
    [DataRow("path(getpath([\"a\",\"b\"]))", "null", "[\"a\",\"b\"]")]
    [DataRow("getpath([\"a\",\"b\"])", "{\"a\":5}", "jq: error (at <stdin>:0): Cannot index number with string (\"b\")")]
    [DataRow("getpath([0])", "{\"a\":5}", "jq: error (at <stdin>:0): Cannot index object with number (0)")]
    [DataRow("getpath(\"a\")", "{\"a\":5}", "jq: error (at <stdin>:0): Path must be specified as an array")]
    [DataRow("getpath([\"a\"];1)", "{}", "jq: error: getpath/2 is not defined at <top-level>, line 1, column 1:\n    getpath([\"a\"];1)\n    ^^^^^^^\njq: 1 compile error\n")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
