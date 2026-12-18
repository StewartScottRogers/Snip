namespace Snip.Jq.Builtins.Strings.UnitTests.Formats;

/// <summary><c>@sh</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqShellFormatTests
{
    [TestMethod]
    [DataRow("\"it's\"", "\"'it'\\\\''s'\"")]
    [DataRow("[1,\"a b\",null,false]", "\"1 'a b' null false\"")]
    [DataRow("\"\\u0000\"", "\"'\\\\0'\"")]
    [DataRow("[[1]]", ": array ([1]) can not be escaped for shell")]
    [DataRow("{\"a\":1}", ": object ({\"a\":1}) can not be escaped for shell")]
    [DataRow("[{}]", ": object ({}) can not be escaped for shell")]
    public void Format_Input_MatchesJq(string input, string expected)
    {
        string actual = StringsProgramRunner.Run("@sh", input);

        Assert.AreEqual(expected, actual);
    }
}
