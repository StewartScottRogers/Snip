using System.Text;

namespace Snip.Conformance.Csvkit;

/// <summary>Piped standard input decoded with <c>-e</c>, as csvkit reconfigures <c>sys.stdin</c> (ADR-0533).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class StandardInputEncodingDifferentialTests
{
    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("other.csv", "a,b\n3,4\n");

    // a,b then 1 and a Latin-1 e with an acute accent, which is not UTF-8.
    private static readonly byte[] Latin = [.. "a,b\n1,"u8, 0xE9, (byte)'\n'];

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("csvcut")]
    [DataRow("csvformat")]
    [DataRow("csvgrep", "-c", "a", "-m", "1")]
    [DataRow("csvjoin")]
    [DataRow("csvjson")]
    [DataRow("csvlook")]
    [DataRow("csvsort")]
    [DataRow("csvstack")]
    [DataRow("csvstat")]
    [DataRow("csvsql")]
    [DataRow("in2csv", "-f", "csv")]
    public async Task LatinBytes_AreDecodedWithTheEncodingOrRefused_MatchesCsvkit(string tool, params string[] options)
    {
        CsvkitToolComparer comparer = new(tool, Fixture);

        await comparer.AssertMatchesWithInputAsync(TestContext, Latin, ["-e", "latin-1", .. options]);
        await comparer.AssertMatchesWithInputAsync(TestContext, Latin, options);
        await comparer.AssertMatchesWithInputAsync(TestContext, Latin, ["-e", "utf-8", .. options]);
    }

    [TestMethod]
    [DataRow("utf-8")]
    [DataRow("utf-8-sig")]
    public async Task ByteOrderMark_IsKeptOrDroppedByTheEncoding_MatchesCsvkit(string encoding) =>
        await new CsvkitToolComparer("csvcut", Fixture)
            .AssertMatchesWithInputAsync(TestContext, [0xEF, 0xBB, 0xBF, .. "a,b\n1,2\n"u8], "-e", encoding, "-c", "1");

    [TestMethod]
    public async Task Utf16_IsDecoded_MatchesCsvkit()
    {
        byte[] input = [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("name;score\nann;1\nbob;2\n")];

        await new CsvkitToolComparer("csvcut", Fixture).AssertMatchesWithInputAsync(TestContext, input, "-e", "utf-16", "-c", "1");
    }

    // The sample is peeked from the bytes; the delimiter is ASCII, so it is found beside a byte that is not UTF-8.
    [TestMethod]
    [DataRow("csvlook")]
    [DataRow("csvjson")]
    public async Task LatinBytes_AreSniffedFromTheirBytes_MatchesCsvkit(string tool) =>
        await new CsvkitToolComparer(tool, Fixture)
            .AssertMatchesWithInputAsync(TestContext, [.. "name;city\nann;Z"u8, 0xE9, .. "\nbob;Rome\n"u8], "-e", "latin-1");

    [TestMethod]
    public async Task SecondInputBesideAFile_IsStackedDecoded_MatchesCsvkit() =>
        await new CsvkitToolComparer("csvstack", Fixture).AssertMatchesWithInputAsync(TestContext, Latin, "-e", "latin-1", "-", "other.csv");

    [TestMethod]
    public async Task Query_IsDecodedWithTheEncodingOrRefused_MatchesCsvkit()
    {
        CsvkitToolComparer comparer = new("sql2csv", Fixture);
        byte[] query = [.. "select '"u8, 0xE9, .. "' as x"u8];

        await comparer.AssertMatchesWithInputAsync(TestContext, query, "-e", "latin-1");
        await comparer.AssertMatchesWithInputAsync(TestContext, query);
    }
}
