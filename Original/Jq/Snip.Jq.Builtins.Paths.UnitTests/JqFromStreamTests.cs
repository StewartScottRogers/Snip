namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>fromstream(stream)</c>, a builtin.jq definition. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqFromStreamTests
{
    [TestMethod]
    [DataRow("fromstream(tostream)", "{\"a\":[1,{\"b\":2}],\"c\":[]}", "{\"a\":[1,{\"b\":2}],\"c\":[]}")]
    [DataRow("[fromstream([[0],1],[[1],2],[[1]])]", "null", "[[1,2]]")]
    [DataRow("[fromstream([[],5],[[],\"x\"])]", "null", "[5,\"x\"]")]
    [DataRow("[fromstream([[0],1],[[0]],[[0],2],[[0]])]", "null", "[[1],[2]]")]
    [DataRow("[fromstream([[\"a\"],1])]", "null", "[]")]
    [DataRow("[fromstream([[0]])]", "null", "[null]")]
    [DataRow("[fromstream([[0],1,2])]", "null", "[null]")]
    [DataRow("fromstream([1])", "null", "null")]
    [DataRow("fromstream([[0],1],[[0]]) | path(.)", "null", "[]")]
    [DataRow("fromstream(1)", "null", "jq: error (at <stdin>:0): Cannot index number with number (0)")]
    [DataRow("fromstream(\"ab\")", "null", "jq: error (at <stdin>:0): Cannot index string with number (0)")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
