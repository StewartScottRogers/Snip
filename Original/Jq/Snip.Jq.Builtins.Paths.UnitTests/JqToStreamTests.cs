namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>tostream</c>, a builtin.jq definition. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqToStreamTests
{
    [TestMethod]
    [DataRow("tostream", "{\"a\":[1,{\"b\":2}],\"c\":[]}", "[[\"a\",0],1]\n[[\"a\",1,\"b\"],2]\n[[\"a\",1,\"b\"]]\n[[\"a\",1]]\n[[\"c\"],[]]\n[[\"c\"]]")]
    [DataRow("[tostream]", "5", "[[[],5]]")]
    [DataRow("[tostream]", "[]", "[[[],[]]]")]
    [DataRow("[tostream]", "{}", "[[[],{}]]")]
    [DataRow("[path(tostream)]", "1", "jq: error (at <stdin>:0): Invalid path expression with result [[],1]")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
