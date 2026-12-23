namespace Snip.Gdu.Options;

[TestClass]
public sealed class GoLogLineTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 23, 12, 0, 0, 249, TimeSpan.Zero);

    [TestMethod]
    [DataRow(0, "2026-12-23T12:00:00.249Z")]
    [DataRow(-420, "2026-12-23T05:00:00.249-07:00")]
    [DataRow(330, "2026-12-23T17:30:00.249+05:30")]
    public void Format_Time_IsRfc3339WithMillisecondsInItsZone(int offsetMinutes, string expected)
    {
        string line = GoLogLine.Format(Noon.ToOffset(TimeSpan.FromMinutes(offsetMinutes)), "INFO", "max cores", ("cores", "2"));

        Assert.AreEqual($"time={expected} level=INFO msg=\"max cores\" cores=2\n", line);
    }

    [TestMethod]
    [DataRow("plain", "plain")]
    [DataRow(@"C:\t", @"C:\t")]
    [DataRow(@"C:\a b", "\"C:\\\\a b\"")]
    [DataRow("", "\"\"")]
    [DataRow("a=b", "\"a=b\"")]
    [DataRow("a\"b", "\"a\\\"b\"")]
    [DataRow("a\nb", "\"a\\nb\"")]
    [DataRow("a\u007fb", "a\u007fb")]
    [DataRow("é", "é")]
    [DataRow("a\u00a0b", "\"a\\u00a0b\"")]
    [DataRow("\ufffd", "\"\ufffd\"")]
    public void Format_Value_IsQuotedWhenSlogQuotesIt(string value, string expected)
    {
        StringAssert.EndsWith(GoLogLine.Format(Noon, "WARN", "reading", ("path", value)), $" level=WARN msg=reading path={expected}\n");
    }

    [TestMethod]
    public void Format_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => GoLogLine.Format(Noon, "INFO", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => GoLogLine.Format(Noon, "INFO", "x", null!));
    }
}
