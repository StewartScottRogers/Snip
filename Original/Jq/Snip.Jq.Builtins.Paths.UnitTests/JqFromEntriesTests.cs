namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>from_entries</c>, a builtin.jq definition: the key from <c>key</c>, <c>Key</c>, <c>name</c> or <c>Name</c>, the value from <c>value</c> or <c>Value</c>. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqFromEntriesTests
{
    [TestMethod]
    [DataRow("from_entries", "[{\"key\":\"a\",\"value\":1},{\"Key\":\"b\",\"Value\":2},{\"name\":\"c\",\"value\":3},{\"Name\":\"d\",\"Value\":4}]", "{\"a\":1,\"b\":2,\"c\":3,\"d\":4}")]
    [DataRow("from_entries", "[{\"key\":\"a\"}]", "{\"a\":null}")]
    [DataRow("from_entries", "[]", "{}")]
    [DataRow("from_entries", "[{\"key\":\"a\",\"value\":1},{\"key\":\"a\",\"value\":2}]", "{\"a\":2}")]
    [DataRow("from_entries", "{\"x\":{\"key\":\"a\",\"value\":1}}", "{\"a\":1}")]
    [DataRow("from_entries", "[{\"k\":\"e\",\"v\":5}]", "jq: error (at <stdin>:0): Cannot use null (null) as object key")]
    [DataRow("from_entries", "[{\"key\":false,\"value\":1}]", "jq: error (at <stdin>:0): Cannot use null (null) as object key")]
    [DataRow("from_entries", "[{\"key\":1,\"value\":1}]", "jq: error (at <stdin>:0): Cannot use number (1) as object key")]
    [DataRow("from_entries", "[{\"key\":true,\"value\":1}]", "jq: error (at <stdin>:0): Cannot use boolean (true) as object key")]
    [DataRow("from_entries", "5", "jq: error (at <stdin>:0): Cannot iterate over number (5)")]
    [DataRow("from_entries", "[5]", "jq: error (at <stdin>:0): Cannot index number with string (\"key\")")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
