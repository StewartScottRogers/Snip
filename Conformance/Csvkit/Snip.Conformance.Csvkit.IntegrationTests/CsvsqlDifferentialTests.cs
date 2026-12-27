namespace Snip.Conformance.Csvkit;

/// <summary>Compares <c>snip csv csvsql</c> with csvkit 2.2.0's <c>csvsql</c> (<see cref="CsvkitToolComparer" />).</summary>
/// <remarks>
/// The database a <c>--db</c> run writes is not compared byte for byte, because each SQLite lays out its own pages;
/// <see cref="Sql2csvDifferentialTests" /> reads such a database back instead.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class CsvsqlDifferentialTests
{
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("p.csv", "id,name,score,joined\n1,Ada,9.5,2024-01-02\n2,Zoë,7,2023-12-31\n3,Cy,,\n")
        .AddFile("q.csv", "id,city\n1,Oslo\n3,\"Lima, Peru\"\n4,Rome\n");

    private static readonly CsvkitToolComparer Comparer = new("csvsql", Fixture);

    private static readonly CsvkitToolComparer DatabaseWriter = new("csvsql", Fixture) { ComparesWrittenFiles = false };

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task NoOption_PrintsTheCreateTableStatement_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "p.csv");

    [TestMethod]
    public async Task Dialect_Sqlite_PrintsItsStatements_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "-i", "sqlite", "p.csv", "q.csv");

    [TestMethod]
    [DataRow("select p.name, q.city from p join q on p.id = q.id order by p.id")]
    [DataRow("select sum(score), count(*) from p")]
    [DataRow("select * from missing")]
    public async Task Query_RunsOverTheFiles_MatchesCsvkit(string query) =>
        await Comparer.AssertMatchesAsync(TestContext, "--query", query, "p.csv", "q.csv");

    [TestMethod]
    public async Task Tables_NamesTheTableTheQueryReads_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--tables", "people", "--query", "select name from people", "p.csv");

    [TestMethod]
    public async Task Insert_IntoADatabaseFile_PrintsNothing_MatchesCsvkit() =>
        await DatabaseWriter.AssertMatchesAsync(TestContext, "--db", "sqlite:///x.db", "--insert", "p.csv");

    [TestMethod]
    public async Task Insert_WithoutADatabase_IsAUsageError_MatchesCsvkit() =>
        await Comparer.AssertMatchesAsync(TestContext, "--insert", "p.csv");

    [TestMethod]
    public async Task Help_PrintsUsage_MatchesCsvkit() => await Comparer.AssertMatchesAsync(TestContext, "-h");
}
