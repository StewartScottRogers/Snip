namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary><c>endswith</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqEndsWithBuiltinTests
{
    [TestMethod]
    [DataRow("endswith(\"bc\")", "\"abc\"", "true")]
    [DataRow("endswith(\"abcd\")", "\"abc\"", "false")]
    [DataRow("endswith(\"\")", "\"abc\"", "true")]
    [DataRow("endswith(\"a\")", "1", ": endswith() requires string inputs")]
    [DataRow("endswith(null)", "\"a\"", ": endswith() requires string inputs")]
    public void Invoke_InputAndSuffix_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
