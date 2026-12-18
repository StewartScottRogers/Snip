namespace Snip.Jq.Builtins.Strings.UnitTests.Formats;

/// <summary><c>@base64</c> and <c>@base64d</c>, measured from the pinned jq-1.8.2.</summary>
[TestClass]
public sealed class JqBase64FormatTests
{
    [TestMethod]
    [DataRow("@base64", "\"é\"", "\"w6k=\"")]
    [DataRow("@base64", "\"ab\"", "\"YWI=\"")]
    [DataRow("@base64", "\"\"", "\"\"")]
    [DataRow("@base64", "1", "\"MQ==\"")]
    [DataRow("@base64", "{\"a\":1}", "\"eyJhIjoxfQ==\"")]
    [DataRow("@base64d", "\"YWI=\"", "\"ab\"")]
    [DataRow("@base64d", "\"YWI\"", "\"ab\"")]
    [DataRow("@base64d", "\"YQ\"", "\"a\"")]
    [DataRow("@base64d", "\"YWJj\"", "\"abc\"")]
    [DataRow("@base64d", "\"\"", "\"\"")]
    [DataRow("@base64d", "\"/w==\"", "\"\uFFFD\"")]
    [DataRow("@base64d", "\"YW=I\"", "\"a\"")]
    [DataRow("@base64d", "\"Y\"", ": string (\"Y\") trailing base64 byte found")]
    [DataRow("@base64d", "1", ": string (\"1\") trailing base64 byte found")]
    [DataRow("@base64d", "\"Y!\"", ": string (\"Y!\") is not valid base64 data")]
    [DataRow("@base64d", "\"YW Jj\"", ": string (\"YW Jj\") is not valid base64 data")]
    [DataRow("@base64d", "\"é\"", ": string (\"é\") is not valid base64 data")]
    public void Format_Input_MatchesJq(string program, string input, string expected)
    {
        string actual = StringsProgramRunner.Run(program, input);

        Assert.AreEqual(expected, actual);
    }
}
