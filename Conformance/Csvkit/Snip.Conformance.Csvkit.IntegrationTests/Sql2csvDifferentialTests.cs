namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv sql2csv</c> with csvkit 2.2.0's <c>sql2csv</c> (<see cref="CsvkitToolComparer" />).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class Sql2csvDifferentialTests
{
    // Written by the SQLite 3.46.1 of the container these tests run in, with a page size of 512: the table
    // people (id INTEGER, name TEXT, score REAL, note TEXT) and three rows, with a NULL, a comma, quotes, a
    // letter outside ASCII and a line feed among them.
    private static readonly byte[] Database = Convert.FromBase64String(
        "U1FMaXRlIGZvcm1hdCAzAAIAAQEAQCAgAAAAAgAAAAIAAAAAAAAAAAAAAAEAAAAEAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAACAC56cQ0AAAABAaMAAaMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABbAQcXGRkBgRF0YWJsZXBlb3BsZXBlb3BsZQJDUkVB" +
        "VEUgVEFCTEUgcGVvcGxlIChpZCBJTlRFR0VSLCBuYW1lIFRFWFQsIHNjb3JlIFJFQUwsIG5vdGUgVEVYVCkNAAAAAwHAAAHgAdMB" +
        "wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
        "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEQMFAREAHwNDeXR3bwps" +
        "aW5lcwsCBQEVAQACWm/DqwceAQUJEwcpQWRhQCMAAAAAAABjb21tYSwgInF1b3RlIg==");

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("people.db", Database)
        .AddFile("people.sql", "select name, score\nfrom people\norder by id\n")
        .AddFile("p.csv", "id,name,score,joined\n1,Ada,9.5,2024-01-02\n2,Zoë,7,2023-12-31\n3,Cy,,\n");

    private static readonly CsvkitToolComparer Comparer = new("sql2csv", Fixture);

    // The database each program writes with its own csvsql differs in its pages, so the files are not compared.
    private static readonly CsvkitToolComparer RoundTrip = new("sql2csv", Fixture)
    {
        CsvsqlArgumentsFirst = ["--db", "sqlite:///x.db", "--insert", "p.csv"],
        ComparesWrittenFiles = false,
    };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("select * from people order by id")]
    [DataRow("select count(*), sum(score) from people")]
    [DataRow("select * from missing")]
    [DataRow("selec")]
    public async Task Query_ReadsADatabaseFile_MatchesCsvkit(string query) =>
        await Comparer.AssertMatchesAsync(TestContext, "--db", "sqlite:///people.db", "--query", query);

    [TestMethod]
    [DataRow("-H")]
    [DataRow("-l")]
    public async Task OutputOption_ShapesTheRows_MatchesCsvkit(string option) =>
        await Comparer.AssertMatchesAsync(TestContext, option, "--db", "sqlite:///people.db", "people.sql");

    [TestMethod]
    public async Task NoQuery_ReadsStandardInput_MatchesCsvkit() =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, "select name from people order by id", "--db", "sqlite:///people.db");

    [TestMethod]
    public async Task Query_AfterCsvsqlInsert_ReadsTheRowsBack_MatchesCsvkit() =>
        await RoundTrip.AssertMatchesAsync(TestContext, "--db", "sqlite:///x.db", "--query", "select * from p order by id");

    [TestMethod]
    public async Task Query_WithAMistake_IsAnError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--query", "selec");

    [TestMethod]
    public async Task Help_PrintsUsage_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-h");
}
