namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>setpath(path; value)</c>. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqSetPathBuiltinTests
{
    [TestMethod]
    [DataRow("setpath([\"a\",\"b\"];1)", "null", "{\"a\":{\"b\":1}}")]
    [DataRow("setpath([];1)", "{\"a\":2}", "1")]
    [DataRow("setpath([\"a\",1];5)", "{\"a\":[0]}", "{\"a\":[0,5]}")]
    [DataRow("setpath([-1];5)", "[1,2]", "[1,5]")]
    [DataRow("setpath([{\"start\":1,\"end\":2}];[\"x\"])", "[1,2,3]", "[1,\"x\",3]")]
    [DataRow("setpath([\"a\"],[\"b\"];1,2)", "{}", "{\"a\":1}\n{\"b\":1}\n{\"a\":2}\n{\"b\":2}")]
    [DataRow("setpath([-5];5)", "[1,2]", "jq: error (at <stdin>:0): Out of bounds negative array index")]
    [DataRow("setpath([\"a\"];1)", "5", "jq: error (at <stdin>:0): Cannot index number with string (\"a\")")]
    [DataRow("setpath([0];1)", "{\"a\":1}", "jq: error (at <stdin>:0): Cannot index object with number (0)")]
    [DataRow("setpath([true];1)", "{}", "jq: error (at <stdin>:0): Cannot index object with boolean (true)")]
    [DataRow("setpath(\"a\";1)", "{}", "jq: error (at <stdin>:0): Path must be specified as an array")]
    [DataRow("setpath([{\"start\":1,\"end\":2}];5)", "[1,2,3]", "jq: error (at <stdin>:0): A slice of an array can only be assigned another array")]
    [DataRow("try setpath([[1]];1) catch .", "[1]", "\"Cannot update field at array index of array\"")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
