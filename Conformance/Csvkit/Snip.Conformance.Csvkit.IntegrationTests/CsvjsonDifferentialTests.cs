namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvjson</c> with csvkit 2.2.0's <c>csvjson</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvjsonDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("csvjson", new FixtureTreeBuilder()
        .AddFile("people.csv", "id,name,score\n1,Ann,9.5\n2,\"Bob, Jr\",7\n3,Zoë,\n")
        .AddFile("places.csv", "id,name,lat,lon\n1,Oslo,59.9,10.7\n2,Rome,41.9,12.5\n")
        .AddFile("repeated.csv", "id,name\n1,a\n1,b\n")
        .AddFile("origin.csv", "name,lat,lon\nhome,51.5,-0.12\nisland,0,0\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task NoOption_WritesAnArrayOfObjects_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "people.csv");

    [TestMethod]
    public async Task Indent_IndentsTheOutput_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-i", "2", "people.csv");

    [TestMethod]
    [DataRow("people.csv")]
    [DataRow("repeated.csv")]
    public async Task Key_WritesAnObjectKeyedByTheColumn_MatchesCsvkit(string file) =>
        await Comparer.AssertMatchesAsync(TestContext, "-k", "id", file);

    [TestMethod]
    public async Task Stream_WritesOneObjectPerLine_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "--stream", "people.csv");

    [TestMethod]
    public async Task LatitudeAndLongitude_WriteGeoJson_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--lat", "lat", "--lon", "lon", "-k", "id", "places.csv");

    // csvjson writes no geometry for a zero coordinate (`if lon and lat`), and its bounding box then fails on it.
    [TestMethod]
    [DataRow(new string[0], DisplayName = "The bounding box raises TypeError")]
    [DataRow(new[] { "--no-bbox" }, DisplayName = "--no-bbox writes a null geometry")]
    [DataRow(new[] { "--stream" }, DisplayName = "--stream writes a null geometry")]
    public async Task PointAtZeroZero_HasNoGeometry_MatchesCsvkit(string[] options) =>
        await Comparer.AssertMatchesAsync(TestContext, ["--lat", "lat", "--lon", "lon", .. options, "origin.csv"]);

    [TestMethod]
    public async Task LatitudeAlone_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--lat", "lat", "places.csv");
}
