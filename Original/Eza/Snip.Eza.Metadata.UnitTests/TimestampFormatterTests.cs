namespace Snip.Eza.Metadata.UnitTests;

[TestClass]
public sealed class TimestampFormatterTests
{
    private static readonly TimeSpan Mountain = TimeSpan.FromHours(-7);
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 12, 17, 4, 59, 40, Mountain).AddTicks(8567329);
    private static readonly TimestampFormatter Formatter = new(new FixedTimeProvider(Now, Mountain));

    [TestMethod]
    [DataRow("default", "2026-12-17T01:02:03-07:00", "17 Dec 01:02")]
    [DataRow("default", "2026-06-01T10:00:00-07:00", " 1 Jun 10:00")]
    [DataRow("default", "2025-03-05T07:08:09-07:00", " 5 Mar  2025")]
    [DataRow("default", "2027-02-01T00:00:00-07:00", " 1 Feb  2027")]
    [DataRow("iso", "2026-12-17T01:02:03-07:00", "12-17 01:02")]
    [DataRow("iso", "2025-03-05T07:08:09-07:00", "2025-03-05")]
    [DataRow("long-iso", "2026-12-16T23:00:00-07:00", "2026-12-16 23:00")]
    [DataRow("long-iso", "2025-03-05T07:08:09-07:00", "2025-03-05 07:08")]
    [DataRow("full-iso", "2026-12-17T01:02:03-07:00", "2026-12-17 01:02:03.000000000 -0700")]
    [DataRow("full-iso", "2026-12-17T11:59:40.8567329Z", "2026-12-17 04:59:40.856732900 -0700")]
    [DataRow("+%Y-old\n%m-%d-new", "2026-06-20T10:00:00-07:00", "06-20-new")]
    [DataRow("+%Y-old\n%m-%d-new", "2025-03-05T07:08:09-07:00", "2025-old")]
    [DataRow("+%H:%M", "2025-03-05T07:08:09-07:00", "07:08")]
    [DataRow("relative", "2026-12-17T01:02:03-07:00", "3 hours")]
    [DataRow("relative", "2027-02-01T00:00:00-07:00", "now")]
    public void Format_EachStyle_MatchesEza(string styleText, string when, string expected)
    {
        Assert.IsTrue(TimeStyle.TryParse(styleText, out TimeStyle? style));

        string text = Formatter.Format(DateTimeOffset.Parse(when, System.Globalization.CultureInfo.InvariantCulture), style);

        Assert.AreEqual(expected, text);
    }

    [TestMethod]
    public void Format_NoTimestamp_IsHyphen()
    {
        string text = Formatter.Format(null, TimeStyle.Default);

        Assert.AreEqual("-", text);
    }

    [TestMethod]
    public void Format_UtcTimestamp_IsShownInTheLocalZoneAndItsYear()
    {
        DateTimeOffset newYearUtc = new(2027, 1, 1, 3, 0, 0, TimeSpan.Zero);

        string text = Formatter.Format(newYearUtc, TimeStyle.Default);

        Assert.AreEqual("31 Dec 20:00", text);
    }

    [TestMethod]
    [DataRow(TimeField.Modified, "17 Dec 01:00")]
    [DataRow(TimeField.Accessed, "17 Dec 02:00")]
    [DataRow(TimeField.Changed, "17 Dec 03:00")]
    [DataRow(TimeField.Created, "17 Dec 04:00")]
    public void Format_EachTimeField_FormatsThatTimestamp(TimeField field, string expected)
    {
        DateTimeOffset day = new(2026, 12, 17, 0, 0, 0, Mountain);
        EntryMetadata entry = new(EntryKind.File, 0)
        {
            Modified = day.AddHours(1),
            Accessed = day.AddHours(2),
            Changed = day.AddHours(3),
            Created = day.AddHours(4),
        };

        string text = Formatter.Format(entry.Timestamp(field), TimeStyle.Default);

        Assert.AreEqual(expected, text);
    }
}
