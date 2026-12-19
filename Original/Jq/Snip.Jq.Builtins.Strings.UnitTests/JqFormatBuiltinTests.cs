namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>
/// <c>format</c> and the <c>@name</c> formats behind it, measured from the pinned jq-1.8.2.
/// </summary>
[TestClass]
public sealed class JqFormatBuiltinTests
{
    [TestMethod]
    [DataRow("@text, @json", "\"a\"", "\"a\"\n\"\\\"a\\\"\"")]
    [DataRow("@text, @json", "[1,\"a\"]", "\"[1,\\\"a\\\"]\"\n\"[1,\\\"a\\\"]\"")]
    [DataRow("@json \"v=\\(.)\"", "[1]", "\"v=[1]\"")]
    [DataRow("format(\"json\"), format(\"text\")", "\"a\"", "\"\\\"a\\\"\"\n\"a\"")]
    [DataRow("format(\"csv\")", "\"a\"", ": string (\"a\") cannot be csv-formatted, only array")]
    [DataRow("format(1)", "\"a\"", ": number (1) is not a valid format")]
    [DataRow("format(\"bogus\")", "\"a\"", ": bogus is not a valid format")]
    [DataRow("@base32", "\"a\"", ": base32 is not a valid format")]
    [DataRow("@base32d", "\"ME======\"", ": base32d is not a valid format")]
    public void Invoke_FormatName_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
