namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>truncate_stream(stream)</c>, a builtin.jq definition: the input is the depth, and the stream runs on null. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqTruncateStreamTests
{
    [TestMethod]
    [DataRow("[1|truncate_stream([[0],1],[[1,0],2],[[1,0]],[[1]])]", "1", "[[[0],2],[[0]]]")]
    [DataRow("[fromstream(1|truncate_stream([[0],1],[[1,0],2],[[1,0]],[[1]]))]", "null", "[[2]]")]
    [DataRow("[1|truncate_stream(tostream)]", "{\"a\":[1,{\"b\":2}]}", "[]")]
    [DataRow("[1|truncate_stream([1])]", "1", "[]")]
    [DataRow("[.|truncate_stream([[0],1])]", "\"x\"", "[]")]
    [DataRow("[truncate_stream(5)]", "1", "jq: error (at <stdin>:0): Cannot index number with number (0)")]
    [DataRow("[1|truncate_stream(\"abc\")]", "1", "jq: error (at <stdin>:0): Cannot index string with number (0)")]
    [DataRow("[truncate_stream(1; [[0],1])]", "null", "jq: error: truncate_stream/2 is not defined at <top-level>, line 1, column 2:\n    [truncate_stream(1; [[0],1])]\n     ^^^^^^^^^^^^^^^\njq: 1 compile error\n")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
