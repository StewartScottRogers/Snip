namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv in2csv</c> with csvkit 2.2.0's <c>in2csv</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class In2csvDifferentialTests
{
    private static readonly CsvkitToolComparer Comparer = new("in2csv", new FixtureTreeBuilder()
        .AddFile("records.json", "[{\"id\": 1, \"name\": \"Ann\"}, {\"id\": 2, \"name\": \"Zoë\", \"tag\": {\"x\": 5}}]\n")
        .AddFile("keyed.json", "{\"rows\": [{\"id\": 1}, {\"id\": 2}]}\n")
        .AddFile("lines.ndjson", "{\"id\": 1, \"ok\": true}\n{\"id\": 2, \"ok\": false}\n")
        .AddFile("places.geojson", "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"id\": 7, \"properties\": {\"name\": \"Oslo\"}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [10.7, 59.9]}}]}\n")
        .AddFile("fixed.txt", "Ann  42\nBob   7\n")
        .AddFile("schema.csv", "column,start,length\nname,0,5\nage,5,2\n")
        .AddFile("semicolons.csv", "a;b\n1;2024-01-02\n"));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("records.json")]
    [DataRow("semicolons.csv")]
    public async Task NoFormat_IsTakenFromTheFileExtension_MatchesCsvkit(string file) =>
        await Comparer.AssertMatchesAsync(TestContext, file);

    [TestMethod]
    [DataRow("ndjson", "lines.ndjson")]
    [DataRow("geojson", "places.geojson")]
    public async Task Format_ReadsTheFileInThatFormat_MatchesCsvkit(string format, string file) =>
        await Comparer.AssertMatchesAsync(TestContext, "-f", format, file);

    [TestMethod]
    public async Task Key_ReadsTheArrayUnderThatKey_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-k", "rows", "keyed.json");

    [TestMethod]
    public async Task Schema_ReadsFixedWidthFields_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-f", "fixed", "-s", "schema.csv", "fixed.txt");

    [TestMethod]
    public async Task Format_ReadsStandardInputInThatFormat_MatchesCsvkit() =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, "[{\"a\": 1.50, \"b\": null}]", "-f", "json");

    [TestMethod]
    public async Task UnknownExtension_IsAUsageError_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "fixed.txt");
}
