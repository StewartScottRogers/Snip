namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary><c>split/1</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqSplitBuiltinTests
{
    [TestMethod]
    [DataRow("split(\",\")", "\"a,b,,c,\"", "[\"a\",\"b\",\"\",\"c\",\"\"]")]
    [DataRow("split(\"\")", "\"a😀b\"", "[\"a\",\"😀\",\"b\"]")]
    [DataRow("split(\",\")", "\"\"", "[]")]
    [DataRow("split(\"\")", "\"\"", "[]")]
    [DataRow("split(\"ab\")", "\"abab\"", "[\"\",\"\",\"\"]")]
    [DataRow("split(\",\")", "\",\"", "[\"\",\"\"]")]
    [DataRow("split(\",\")", "1", ": split input and separator must be strings")]
    [DataRow("split(1)", "\"a\"", ": split input and separator must be strings")]
    public void Invoke_InputAndSeparator_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
