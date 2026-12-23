namespace Snip.Conformance.Miller;

/// <summary>Compares how the two programs find time zones by name with the pinned mlr 6.24.0 of the platform (ADR-0267).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerTimeZoneDifferentialTests
{
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-n", "put", "end{print strftime_local(0, \"%Y-%m-%d %H\", \"Asia/Tokyo\")}")]
    [DataRow("-n", "put", "end{print localtime2sec(\"1970-01-01 09:00:00\", \"Asia/Tokyo\")}")]
    [DataRow("-n", "put", "end{print sec2localtime(0, 0, \"Tokyo Standard Time\")}")]
    [DataRow("-n", "put", "end{print sec2localtime(0, 0, \"No/Such_Zone\")}")]
    [DataRow("-n", "--tz", ":UTC", "put", "end{print sec2localtime(0); print localtime2sec(\"1970-01-01 09:00:00\")}")]
    [DataRow("-n", "--tz", "Local", "put", "end{print sec2localtime(0) == strftime_local(0, \"%Y-%m-%d %H:%M:%S\", \"Local\")}")]
    public async Task Run_ZoneNames_MatchMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("-n", "--tz", "Asia/Tokyo", "put", "end{print sec2localtime(0); print localtime2sec(\"1970-01-01 09:00:00\")}")]
    [DataRow("-n", "put", "end{print 1; ENV[\"TZ\"] = \"Asia/Tokyo\"; print sec2localtime(0)}")]
    [DataRow("--icsv", "--ojson", "put", "print NR; NR == 2 {ENV[\"TZ\"] = \"Asia/Tokyo\"}", "in.csv")]
    public async Task Run_TzNamesAZoneOnlySomePlatformsHave_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(OperatingSystem.IsWindows() ? 1 : 0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("-n", "--tz", "No/Such_Zone", "cat")]
    [DataRow("-n", "--tz", "No/Such_Zone", "-i", "nosuch", "cat")]
    [DataRow("--tz", "No/Such_Zone", "version")]
    [DataRow("--tz", "No/Such_Zone", "cat", "nosuch.csv")]
    [DataRow("-n", "--tz", "No/Such_Zone", "put", "$x=")]
    [DataRow("-n", "put", "end{ENV[\"TZ\"] = \"::UTC\"; print 1}")]
    public async Task Run_TzNamesNoZone_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);
}
