namespace Snip.Fd.Filters.UnitTests;

[TestClass]
public sealed class TimeConstraintTests
{
    private static readonly TimeZoneInfo MinusSeven = TimeZoneInfo.CreateCustomTimeZone("Test-7", TimeSpan.FromHours(-7), "Test-7", "Test-7");

    private static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

    private static readonly FixedClock Clock = new(Now, MinusSeven);

    [TestMethod]
    public void TryParse_Duration_ReferenceIsThatLongBeforeNow()
    {
        Assert.IsTrue(TimeConstraint.TryParse("2d", TimeConstraintKind.ChangedWithin, Clock, out TimeConstraint? constraint));
        Assert.AreEqual(new TimeConstraint(TimeConstraintKind.ChangedWithin, Now.AddDays(-2)), constraint);
    }

    [TestMethod]
    [DataRow("2020-06-15", "2020-06-15T00:00:00-07:00")]
    [DataRow("2020-06-15 12:00", "2020-06-15T12:00:00-07:00")]
    [DataRow("2020-06-15 12:00:01", "2020-06-15T12:00:01-07:00")]
    [DataRow("2020-06-15T12:00:01", "2020-06-15T12:00:01-07:00")]
    [DataRow("2020-06-15 12:00:01.5", "2020-06-15T12:00:01.5-07:00")]
    [DataRow("2020-06-15T12:00:01Z", "2020-06-15T12:00:01+00:00")]
    [DataRow("2020-06-16T00:00:00+02:00", "2020-06-16T00:00:00+02:00")]
    [DataRow("2020-06-16T00:00:00-03:30", "2020-06-16T00:00:00-03:30")]
    [DataRow("@1592222401", "2020-06-15T12:00:01+00:00")]
    [DataRow("@-1", "1969-12-31T23:59:59+00:00")]
    public void TryParse_Date_ReferenceIsThatTime(string text, string expected)
    {
        Assert.IsTrue(TimeConstraint.TryParse(text, TimeConstraintKind.ChangedBefore, Clock, out TimeConstraint? constraint));
        Assert.AreEqual(DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), constraint!.Reference);
        Assert.AreEqual(TimeConstraintKind.ChangedBefore, constraint.Kind);
    }

    [TestMethod]
    [DataRow("nope")]
    [DataRow("10")]
    [DataRow("@x")]
    [DataRow("@99999999999999")]
    [DataRow("2020-6-16")]
    [DataRow("2020-06-16 1:00:00")]
    [DataRow("2020-02-30")]
    [DataRow("3000y")]
    public void TryParse_NotDateOrDuration_Fails(string text)
    {
        Assert.IsFalse(TimeConstraint.TryParse(text, TimeConstraintKind.ChangedWithin, Clock, out TimeConstraint? constraint));
        Assert.IsNull(constraint);
    }

    [TestMethod]
    [DataRow(-1, true)]
    [DataRow(0, false)]
    [DataRow(1, false)]
    public void IsSatisfiedBy_ChangedBefore_KeepsEntriesStrictlyBefore(int offsetSeconds, bool expected)
    {
        TimeConstraint constraint = new(TimeConstraintKind.ChangedBefore, FilterEntries.Noon);

        Assert.AreEqual(expected, constraint.IsSatisfiedBy(FilterEntries.ModifiedAt(FilterEntries.Noon.AddSeconds(offsetSeconds))));
    }

    [TestMethod]
    [DataRow(-1, false)]
    [DataRow(0, false)]
    [DataRow(1, true)]
    public void IsSatisfiedBy_ChangedWithin_KeepsEntriesStrictlyAfter(int offsetSeconds, bool expected)
    {
        TimeConstraint constraint = new(TimeConstraintKind.ChangedWithin, FilterEntries.Noon);

        Assert.AreEqual(expected, constraint.IsSatisfiedBy(FilterEntries.ModifiedAt(FilterEntries.Noon.AddSeconds(offsetSeconds))));
    }

    [TestMethod]
    public void IsSatisfiedBy_Directory_ComparesItsTimeToo()
    {
        TimeConstraint constraint = new(TimeConstraintKind.ChangedBefore, FilterEntries.Noon.AddDays(1));

        Assert.IsTrue(constraint.IsSatisfiedBy(FilterEntries.Directory("d")));
    }

    [TestMethod]
    [DataRow(TimeConstraintKind.ChangedBefore)]
    [DataRow(TimeConstraintKind.ChangedWithin)]
    public void IsSatisfiedBy_TimeThatCouldNotBeRead_IsNever(TimeConstraintKind kind) =>
        Assert.IsFalse(new TimeConstraint(kind, FilterEntries.Noon).IsSatisfiedBy(FilterEntries.File("x") with { LastWriteTime = null }));
}
