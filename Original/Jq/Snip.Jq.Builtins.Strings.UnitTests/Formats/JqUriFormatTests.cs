namespace Snip.Jq.Builtins.Strings.UnitTests.Formats;

/// <summary><c>@uri</c> and <c>@urid</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqUriFormatTests
{
    [TestMethod]
    [DataRow("@uri", "\"a b-_.~!*é/?\"", "\"a%20b-_.~%21%2A%C3%A9%2F%3F\"")]
    [DataRow("@uri", "[1]", "\"%5B1%5D\"")]
    [DataRow("@urid", "\"a%20b%C3%A9\"", "\"a bé\"")]
    [DataRow("@urid", "1", "\"1\"")]
    [DataRow("@urid", "\"%4a%4A\"", "\"JJ\"")]
    [DataRow("@urid", "\"a%2\"", ": string (\"a%2\") is not a valid uri encoding")]
    [DataRow("@urid", "\"%zz\"", ": string (\"%zz\") is not a valid uri encoding")]
    [DataRow("@urid", "\"%FF\"", ": string (\"%FF\") is not a valid uri encoding")]
    [DataRow("@urid", "\"%41%\"", ": string (\"%41%\") is not a valid uri encoding")]
    public void Format_Input_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
