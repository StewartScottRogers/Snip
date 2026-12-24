using Snip.Csvkit.In2csv.UnitTests.Dbf;
using Snip.Csvkit.In2csv.UnitTests.Excel;
using Snip.Csvkit.In2csv.UnitTests.Xls;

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
        .AddFile("semicolons.csv", "a;b\n1;2024-01-02\n")
        .AddFile("book.xls", XlsFixture.Book)
        .AddFile("book.xlsx", XlsxFixture.Book)
        .AddFile("people.dbf", DbfFixture.People)
        .AddFile("cells.xls", In2csvBinaryFiles.CellsXls)
        .AddFile("cells.xlsx", In2csvBinaryFiles.CellsXlsx)
        .AddFile("cells1904.xls", In2csvBinaryFiles.Cells1904Xls)
        .AddFile("cells1904.xlsx", In2csvBinaryFiles.Cells1904Xlsx)
        .AddFile("binary.dbf", In2csvBinaryFiles.BinaryNumbersDbf)
        .AddFile("notes.dbf", In2csvBinaryFiles.NotesDbf)
        .AddFile("notes.dbt", In2csvBinaryFiles.NotesDbt)
        .AddFile("numbers.dbf", In2csvBinaryFiles.TextNumbersDbf)
        .AddFile("cp437.dbf", In2csvBinaryFiles.TextDbf(0x01, 0x81, 0x9B, 0xE1))
        .AddFile("cp866.dbf", In2csvBinaryFiles.TextDbf(0x65, 0x8F, 0xE0, 0xA8, 0xA2, 0xA5, 0xE2))
        .AddFile("cp932.dbf", In2csvBinaryFiles.TextDbf(0x7B, 0x93, 0xFA, 0x96, 0x7B, 0xB1))
        .AddFile("cp1251.dbf", In2csvBinaryFiles.TextDbf(0xC9, 0xCF, 0xF0, 0xE8, 0xE2, 0xE5, 0xF2))
        .AddFile("notascii.dbf", In2csvBinaryFiles.TextDbf(0x00, 0x5A, 0xEB)));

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

    [TestMethod]
    [DataRow("book.xls")]
    [DataRow("book.xlsx")]
    [DataRow("people.dbf")]
    [DataRow("cells.xls")]
    [DataRow("cells.xlsx")]
    [DataRow("cells1904.xls")]
    [DataRow("cells1904.xlsx")]
    [DataRow("binary.dbf")]
    [DataRow("notes.dbf")]
    [DataRow("numbers.dbf")]
    [DataRow("cp437.dbf")]
    [DataRow("cp866.dbf")]
    [DataRow("cp932.dbf")]
    [DataRow("cp1251.dbf")]
    [DataRow("notascii.dbf")]
    public async Task BinaryFile_IsConverted_MatchesCsvkit(string file) => await Comparer.AssertMatchesAsync(TestContext, file);

    [TestMethod]
    [DataRow("cells.xls", "-I")]
    [DataRow("cells.xls", "-H")]
    [DataRow("cells.xls", "-l")]
    [DataRow("cells.xls", "-K", "2")]
    [DataRow("cells.xlsx", "-I")]
    [DataRow("cells.xlsx", "-H")]
    [DataRow("cells.xlsx", "-l")]
    [DataRow("cells.xlsx", "-K", "2")]
    [DataRow("people.dbf", "-I")]
    [DataRow("people.dbf", "-l")]
    public async Task BinaryFile_WithAnOptionThatChangesTheTable_MatchesCsvkit(string file, params string[] options) =>
        await Comparer.AssertMatchesAsync(TestContext, [.. options, file]);

    [TestMethod]
    [DataRow("xls")]
    [DataRow("xlsx")]
    public async Task Format_ReadsAWorkbookFromStandardInput_MatchesCsvkit(string format) =>
        await Comparer.AssertMatchesWithInputAsync(TestContext, format == "xls" ? In2csvBinaryFiles.CellsXls : In2csvBinaryFiles.CellsXlsx, "-f", format);

    [TestMethod]
    [DataRow("book.xls")]
    [DataRow("book.xlsx")]
    [DataRow("cells.xls")]
    [DataRow("cells.xlsx")]
    [DataRow("people.dbf")]
    public async Task Names_ListsTheSheets_MatchesCsvkit(string file) => await Comparer.AssertMatchesAsync(TestContext, "-n", file);

    [TestMethod]
    [DataRow("book.xls", "Second")]
    [DataRow("book.xlsx", "Second")]
    [DataRow("cells.xls", In2csvBinaryFiles.SecondSheetName)]
    [DataRow("cells.xlsx", In2csvBinaryFiles.SecondSheetName)]
    [DataRow("book.xls", "1")]
    [DataRow("book.xlsx", "1")]
    [DataRow("book.xls", "second")]
    [DataRow("book.xlsx", "second")]
    public async Task Sheet_ReadsTheSheetOfThatName_MatchesCsvkit(string file, string sheet) =>
        await Comparer.AssertMatchesAsync(TestContext, "--sheet", sheet, file);

    [TestMethod]
    [DataRow("book.xls", "-")]
    [DataRow("book.xls", "1")]
    [DataRow("book.xls", "Second,0")]
    [DataRow("book.xls", "Second,Missing")]
    [DataRow("book.xls", "2")]
    [DataRow("book.xlsx", "-")]
    [DataRow("book.xlsx", "1")]
    [DataRow("book.xlsx", "Second,0")]
    [DataRow("book.xlsx", "Second,Missing")]
    [DataRow("book.xlsx", "2")]
    [DataRow("cells.xls", "-")]
    [DataRow("cells.xlsx", "-")]
    public async Task WriteSheets_WritesTheListedSheets_MatchesCsvkit(string file, string sheets)
    {
        await Comparer.AssertMatchesAsync(TestContext, "--write-sheets", sheets, file);
        await Comparer.AssertMatchesAsync(TestContext, "--write-sheets", sheets, "--use-sheet-names", file);
    }

    [TestMethod]
    [DataRow("xls", "a/b")]
    [DataRow("xls", "../escaped")]
    [DataRow("xls", "x/../../escaped")]
    [DataRow("xls", "there/../../escaped")]
    [DataRow("xls", "..")]
    [DataRow("xls", @"..\escaped")]
    [DataRow("xlsx", "a/b")]
    [DataRow("xlsx", "../escaped")]
    [DataRow("xlsx", "x/../../escaped")]
    [DataRow("xlsx", "there/../../escaped")]
    [DataRow("xlsx", "..")]
    [DataRow("xlsx", @"..\escaped")]
    public async Task WriteSheets_SheetNameThatIsAPath_MatchesCsvkit(string format, string sheetName)
    {
        // The workbook is one folder down, so a file that leaves its folder still lands in the fixture and is compared.
        string file = $"in/book.{format}";
        CsvkitToolComparer comparer = new("in2csv", new FixtureTreeBuilder()
            .AddDirectory("in/book_there")
            .AddFile(file, format == "xls" ? In2csvBinaryFiles.ThreeSheetXls(sheetName) : In2csvBinaryFiles.ThreeSheetXlsx(sheetName)));

        await comparer.AssertMatchesAsync(TestContext, "--write-sheets", "-", "--use-sheet-names", file);
    }
}
