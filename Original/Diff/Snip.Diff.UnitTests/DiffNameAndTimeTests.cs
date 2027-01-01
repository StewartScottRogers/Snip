namespace Snip.Diff;

[TestClass]
public sealed class DiffNameAndTimeTests
{
    [TestMethod]
    [DataRow("a", "a")]
    [DataRow("a'b?\\", "a'b?\\")]
    [DataRow("a b", "\"a b\"")]
    [DataRow("a\"\\", "\"a\\\"\\\\\"")]
    [DataRow("\a\b\t\n\v\f\r\u0001", "\"\\a\\b\\t\\n\\v\\f\\r\\001\"")]
    [DataRow("caf\u00e9", "\"caf\\303\\251\"")]
    public void InHeader_InTheCLocale_QuotesAsCWould(string name, string expected) =>
        Assert.AreEqual(expected, new DiffNames(_ => null).InHeader(name));

    [TestMethod]
    [DataRow("a:b]", "a:b]")]
    [DataRow("", "''")]
    [DataRow("a b", "'a b'")]
    [DataRow("#a", "'#a'")]
    [DataRow("~", "'~'")]
    [DataRow("{", "'{'")]
    [DataRow("a'b", "\"a'b\"")]
    [DataRow("a'\"b", "'a'\\''\"b'")]
    [DataRow("a\tb", "'a'$'\\t''b'")]
    [DataRow("\t\tab", "''$'\\t\\t''ab'")]
    [DataRow("ab\t", "'ab'$'\\t'")]
    [DataRow("a'\n", "'a'\\'''$'\\n'")]
    [DataRow("caf\u00e9", "'caf'$'\\303\\251'")]
    public void InMessage_InTheCLocale_QuotesForAShell(string name, string expected) =>
        Assert.AreEqual(expected, new DiffNames(_ => null).InMessage(name));

    [TestMethod]
    [DataRow("LC_ALL", "C.UTF-8", "caf\u00e9")]
    [DataRow("LC_CTYPE", "en_US.utf8", "caf\u00e9")]
    [DataRow("LANG", "POSIX", "'caf'$'\\303\\251'")]
    public void InMessage_FollowsTheLocale(string variable, string value, string expected) =>
        Assert.AreEqual(expected, new DiffNames(name => name == variable ? value : null).InMessage("caf\u00e9"));

    [TestMethod]
    [DataRow(null, "2026-01-02 05:04:05.123456700 +0200")]
    [DataRow("UTC0", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("UTC", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XYZ-5:30", "2026-01-02 08:34:05.123456700 +0530")]
    [DataRow(":XYZ+3", "2026-01-02 00:04:05.123456700 -0300")]
    [DataRow("nonsense", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XY3", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XYZ14", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XYZ3:60", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XYZ3:0:0", "2026-01-02 03:04:05.123456700 +0000")]
    [DataRow("XYZ", "2026-01-02 03:04:05.123456700 +0000")]
    public void Format_UsesTheZoneOfTz(string? variable, string expected)
    {
        TimeZoneInfo local = TimeZoneInfo.CreateCustomTimeZone("two", TimeSpan.FromHours(2), "two", "two");
        DateTime time = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddTicks(1234567);

        Assert.AreEqual(expected, new DiffTimestamps(_ => variable, local).Format(time));
    }

    [TestMethod]
    public void TheCommandDescribesItself()
    {
        DiffCommand command = new();

        Assert.AreEqual("diff", command.Name);
        Assert.AreEqual("Compare files and folders line by line", command.Summary);
        Assert.AreEqual("diff", command.Upstream.Name);
        Assert.IsTrue(command.IsPorted);
        StringAssert.StartsWith(command.AiHelp, "## snip diff ");
    }
}
