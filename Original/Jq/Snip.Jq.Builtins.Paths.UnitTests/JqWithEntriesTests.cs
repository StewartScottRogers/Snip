namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// jq's <c>with_entries(f)</c>, a builtin.jq definition. Each expected text is jq-1.8.2's own output for the program and input, measured with the pinned binary and
/// <c>-c</c>.
/// </summary>
[TestClass]
public sealed class JqWithEntriesTests
{
    [TestMethod]
    [DataRow("with_entries(.value += 1)", "{\"a\":1,\"b\":2}", "{\"a\":2,\"b\":3}")]
    [DataRow("with_entries(select(.key != \"a\"))", "{\"a\":1,\"b\":2}", "{\"b\":2}")]
    [DataRow("with_entries(.key |= \"x\" + .)", "{\"a\":1}", "{\"xa\":1}")]
    [DataRow("with_entries(empty)", "{\"a\":1}", "{}")]
    [DataRow("with_entries(.,.)", "{\"a\":1}", "{\"a\":1}")]
    [DataRow("with_entries(.)", "[10,20]", "jq: error (at <stdin>:0): Cannot use number (0) as object key")]
    [DataRow("with_entries(.)", "5", "jq: error (at <stdin>:0): number (5) has no keys")]
    [DataRow("with_entries(.value)", "{\"a\":1}", "jq: error (at <stdin>:0): Cannot index number with string (\"key\")")]
    public void Run_Program_GivesJqsOutput(string program, string input, string expected)
    {
        string actual = PathsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
