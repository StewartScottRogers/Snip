namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary><c>startswith</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqStartsWithBuiltinTests
{
    [TestMethod]
    [DataRow("startswith(\"ab\")", "\"abc\"", "true")]
    [DataRow("startswith(\"abcd\")", "\"abc\"", "false")]
    [DataRow("startswith(\"\")", "\"abc\"", "true")]
    [DataRow("startswith(\"a\")", "1", ": startswith() requires string inputs")]
    [DataRow("startswith(1)", "\"a\"", ": startswith() requires string inputs")]
    public void Invoke_InputAndPrefix_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
