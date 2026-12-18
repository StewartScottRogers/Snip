namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>to_entries</c>, a builtin.jq definition. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqToEntriesTests
{
    [TestMethod]
    [DataRow("to_entries", "{\"b\":1,\"a\":[2]}", "[{\"key\":\"b\",\"value\":1},{\"key\":\"a\",\"value\":[2]}]")]
    [DataRow("to_entries", "[5,6]", "[{\"key\":0,\"value\":5},{\"key\":1,\"value\":6}]")]
    [DataRow("to_entries", "{}", "[]")]
    [DataRow("to_entries", "[]", "[]")]
    [DataRow("to_entries", "5", "jq: error (at <stdin>:0): number (5) has no keys")]
    [DataRow("to_entries", "null", "jq: error (at <stdin>:0): null (null) has no keys")]
    [DataRow("path(to_entries)", "{\"a\":1}", "jq: error (at <stdin>:0): Invalid path expression with result [{\"key\":\"a\",\"value\":1}]")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
