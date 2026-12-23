namespace Snip.Miller;

/// <summary>What <c>snip data</c> does with a <c>TZ</c> that names a zone or none, as measured with mlr 6.24.0 on Windows and Linux.</summary>
[TestClass]
public sealed class MillerTimeZoneVariableTests
{
    private const string Malformed = "mlr: TZ environment variable appears malformed: \"Asia/Tokyo\"\n";

    [TestMethod]
    public void Run_ZoneArgumentWithNoDatabase_PrintsError()
    {
        (int, string, string) actual = FakeMillerSystem.Run("-n", "put", "end{print strftime_local(0, \"%Y-%m-%d %H\", \"Asia/Tokyo\")}");

        Assert.AreEqual((0, "(error)\n", ""), actual);
    }

    [TestMethod]
    [DataRow("-n", "--tz", "Asia/Tokyo", "put", "end{print sec2localtime(0)}")]
    [DataRow("-n", "--tz", "Asia/Tokyo", "cat")]
    [DataRow("-n", "--tz", "Asia/Tokyo", "put", "$x=")]
    [DataRow("-n", "--tz", "Asia/Tokyo", "-i", "nosuch", "cat")]
    [DataRow("--tz", "Asia/Tokyo", "version")]
    public void Run_TimeZoneFlagNamesNoZone_StopsBeforeAnythingRuns(params string[] arguments)
    {
        Assert.AreEqual((1, "", Malformed), FakeMillerSystem.Run(arguments));
    }

    [TestMethod]
    public void Run_TzVariableNamesNoZone_StopsBeforeAnythingRuns()
    {
        FakeMillerSystem system = new();
        system.Variables["TZ"] = "Asia/Tokyo";

        Assert.AreEqual((1, "", Malformed), FakeMillerSystem.RunWith(system, "", "-n", "cat"));
        Assert.AreEqual((0, "mlr 6.24.0\n", ""), FakeMillerSystem.RunWith(system, "", "--version"));
        Assert.AreEqual((0, "", ""), FakeMillerSystem.RunWith(system, "", "-n", "--tz", "UTC", "cat"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("UTC")]
    [DataRow(":UTC")]
    [DataRow("Local")]
    [DataRow(":")]
    public void Run_TimeZoneFlagNeedsNoDatabase_Runs(string timeZone)
    {
        Assert.AreEqual((0, "1\n", ""), FakeMillerSystem.Run("-n", "--tz", timeZone, "put", "end{print 1}"));
    }

    [TestMethod]
    [DataRow("\"Asia/Tokyo\"", "Asia/Tokyo")]
    [DataRow("\"::UTC\"", "::UTC")]
    [DataRow("5", "5")]
    [DataRow("{}", "{}")]
    public void Run_ProgramAssignsTzThatNamesNoZone_StopsAfterEarlierOutput(string value, string shown)
    {
        (int, string, string) actual = FakeMillerSystem.Run("-n", "put", $"end{{print 1; ENV[\"TZ\"] = {value}; print 2}}");

        Assert.AreEqual((1, "1\n", $"mlr: TZ environment variable appears malformed: \"{shown}\"\n"), actual);
    }

    [TestMethod]
    public void Run_ProgramAssignsTzWhileRecordsFlow_WritesEarlierRecords()
    {
        (int, string, string) actual = FakeMillerSystem.Run("--icsv", "--ocsv", "put", "NR == 2 {ENV[\"TZ\"] = \"Asia/Tokyo\"}", "in.csv");

        Assert.AreEqual((1, "a,b\n1,2\n", Malformed), actual);
    }

    [TestMethod]
    [DataRow("ENV[\"TZ\"] = \"UTC\"; print sec2localtime(0)", "1970-01-01 00:00:00\n")]
    [DataRow("ENV[\"tz\"] = \"Asia/Tokyo\"; print ENV[\"tz\"]", "Asia/Tokyo\n")]
    [DataRow("ENV[\"X\"] = \"y\"; unset ENV[\"X\"]; print ENV[\"X\"] . \"|\"", "|\n")]
    public void Run_ProgramChangesOtherVariablesOrNamesAZone_GoesOn(string statements, string expected)
    {
        Assert.AreEqual((0, expected, ""), FakeMillerSystem.Run("-n", "put", $"end{{{statements}}}"));
    }
}
