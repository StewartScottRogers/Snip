using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares USV and ASV input and output, and separators given as byte escapes, with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerUsvAsvDifferentialTests
{
    private const string Csv = "a,b\n1,x y\n3,\u00e9\n";
    private const string Json = "{\"a\":1,\"b\":\"x y\"}\n{\"a\":3,\"b\":\"\u00e9\"}\n";
    private const string Usv = "a\u241fb\u241e1\u241fx y\u241e3\u241f\u00e9\u241e";
    private const string Asv = "a\u001fb\u001e1\u001fx y\u001e3\u001f\u00e9\u001e";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--ousv", Usv)]
    [DataRow("--ousvlite", Usv)]
    [DataRow("--oasv", Asv)]
    [DataRow("--oasvlite", Asv)]
    public async Task CsvAndJsonInput_WrittenWithTheSeparators_MatchesMlr(string outputFormat, string expected)
    {
        ProcessResult fromCsv = await MillerComparer.AssertMatchesWithInputAsync(TestContext, Csv, "--icsv", outputFormat, "cat");
        ProcessResult fromJson = await MillerComparer.AssertMatchesWithInputAsync(TestContext, Json, "--ijson", outputFormat, "cat");

        Assert.AreEqual((0, expected), (fromCsv.ExitCode, Encoding.UTF8.GetString(fromCsv.StandardOutput.Span)));
        Assert.AreEqual((0, expected), (fromJson.ExitCode, Encoding.UTF8.GetString(fromJson.StandardOutput.Span)));
    }

    [TestMethod]
    [DataRow(Usv, "--iusv", "--ojson")]
    [DataRow(Usv, "--iusvlite", "--ojson")]
    [DataRow(Usv, "--usv")]
    [DataRow(Usv, "--usvlite")]
    [DataRow(Usv, "--iusv", "--implicit-csv-header", "--ocsv")]
    [DataRow(Asv, "--iasv", "--ojson")]
    [DataRow(Asv, "--iasvlite", "--ojson")]
    [DataRow(Asv, "--asv")]
    [DataRow(Asv, "--asvlite")]
    [DataRow(Asv, "--iasv", "--implicit-csv-header", "--ocsv")]
    public async Task SeparatedInput_Cat_MatchesMlr(string input, params string[] flags) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, [.. flags, "cat"])).ExitCode);

    [TestMethod]
    [DataRow(@"\xe2\x90\x9f")]
    [DataRow(@"\342\220\237")]
    [DataRow(@"\XE2\X90\X9F")]
    [DataRow(@"\u241f")]
    [DataRow("usv_fs")]
    public async Task FieldSeparatorOfThreeBytes_ReadAndWritten_MatchesMlr(string separator)
    {
        ProcessResult read = await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1\u241fb=2\n", "--idkvp", "--ojson", "--ifs", separator, "cat");
        ProcessResult written = await MillerComparer.AssertMatchesWithInputAsync(TestContext, Csv, "--icsv", "--odkvp", "--ofs", separator, "cat");
        ProcessResult variable = await MillerComparer.AssertMatchesAsync(TestContext, "-n", "--ofs", separator, "put", "end{print \"x\" . OFS . \"y\"}");

        Assert.AreEqual((0, 0, 0), (read.ExitCode, written.ExitCode, variable.ExitCode));
    }

    /// <summary>mlr's CSV takes a separator of one byte only, and uses the byte's value as a code point.</summary>
    [TestMethod]
    [DataRow(@"\xe2\x90\x9f", 1)]
    [DataRow(@"\xc3\xa9", 1)]
    [DataRow("\u00e9", 1)]
    [DataRow(@"\xe9", 0)]
    [DataRow(@"\xff", 0)]
    [DataRow(@"\x3b", 0)]
    public async Task CsvFieldSeparator_ReadAndWritten_MatchesMlr(string separator, int exitCode)
    {
        ProcessResult read = await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a\u00e9b\n1\u00e92\n", "--icsv", "--ojson", "--ifs", separator, "cat");
        ProcessResult written = await MillerComparer.AssertMatchesWithInputAsync(TestContext, Csv, "--icsv", "--ocsv", "--ofs", separator, "cat");

        Assert.AreEqual((exitCode, exitCode), (read.ExitCode, written.ExitCode));
    }
}
