namespace Snip.Jq.Builtins.Strings.UnitTests.Formats;

/// <summary><c>@html</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqHtmlFormatTests
{
    [TestMethod]
    [DataRow("\"<&>'\\\"\"", "\"&lt;&amp;&gt;&apos;&quot;\"")]
    [DataRow("[1,\"<\"]", "\"[1,&quot;&lt;&quot;]\"")]
    [DataRow("null", "\"null\"")]
    [DataRow("\"\\u0000\"", "\"\\\\0\"")]
    public void Format_Input_MatchesJq(string input, string expected)
    {
        string actual = StringsProgramRunner.Run("@html", input);

        Assert.AreEqual(expected, actual);
    }
}
