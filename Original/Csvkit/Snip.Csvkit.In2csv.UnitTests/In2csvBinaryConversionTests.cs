using Snip.Csvkit.In2csv.UnitTests.Dbf;
using Snip.Csvkit.In2csv.UnitTests.Excel;
using Snip.Csvkit.In2csv.UnitTests.Xls;
using Snip.SideEffects;

namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>
/// in2csv's xls, xlsx and dbf formats: xls measured from csvkit 2.2.0's in2csv on the same bytes, the others pinned from csvkit 2.2.0's <c>in2csv.py</c> lines 104-205, agate-excel 0.4.3's
/// <c>table_xlsx.py</c>, agate-dbf 0.2.4's <c>table.py</c>, openpyxl 3.1.5 and dbfread 2.0.7.
/// </summary>
[TestClass]
public sealed class In2csvBinaryConversionTests
{
    private static string Lines(string csv) => csv.Replace("\n", Environment.NewLine, StringComparison.Ordinal);

    [TestMethod]
    [DataRow(new[] { "book.xlsx" }, XlsxFixture.DataCsv, DisplayName = "The active sheet: text, numbers, dates, datetimes, times and bools")]
    [DataRow(new[] { "book.xlsx", "--reset-dimensions" }, XlsxFixture.DataCsv, DisplayName = "--reset-dimensions recalculates the same size")]
    [DataRow(new[] { "--sheet", "Second", "book.xlsx" }, XlsxFixture.SecondCsv, DisplayName = "--sheet by name; a one-cell dimension is recalculated")]
    [DataRow(new[] { "-n", "book.xlsx" }, "Data\nSecond\n", DisplayName = "-n lists the sheets (in2csv.py lines 104-108)")]
    [DataRow(new[] { "-H", "book.xlsx" }, "a,b,c,d,e,f\nname,amount,born,stamp,at,ok\nAlice,1,2023-01-01,2023-01-01 18:00:00,12:00:00,True\nBob,2.5,2023-03-15,2023-03-15 12:00:00,18:00:00,False\n", DisplayName = "-H: the header row is data, so every column is Text of str(value)")]
    [DataRow(new[] { "-I", "book.xlsx" }, "name,amount,born,stamp,at,ok\nAlice,1,2023-01-01,2023-01-01 18:00:00,12:00:00,True\nBob,2.5,2023-03-15,2023-03-15 12:00:00,18:00:00,False\n", DisplayName = "-I: Text of str(value)")]
    [DataRow(new[] { "-K", "1", "book.xlsx" }, "Alice,1,2023-01-01 00:00:00,2023-01-01 18:00:00,12:00:00,True\nBob,2.5,2023-03-15,2023-03-15T12:00:00,18:00:00,False\n", DisplayName = "-K 1: the names are str() of the second row's raw values")]
    [DataRow(new[] { "book.xls" }, XlsFixture.DataCsv, DisplayName = "xls: the first sheet's text, numbers, dates, datetimes, bools and errors")]
    [DataRow(new[] { "-n", "book.xls" }, "Data\nSecond\n", DisplayName = "xls: -n lists the sheets")]
    [DataRow(new[] { "--sheet", "Second", "book.xls" }, XlsFixture.SecondCsv, DisplayName = "xls: --sheet by name")]
    [DataRow(new[] { "-H", "book.xls" }, "a,b,c,d,e,f\nname,amount,born,stamp,ok,err\nAlice,1.0,2023-01-01,2023-01-01 18:00:00,1,7\nZo\u00e9,2.5,2023-03-15,2023-03-15 12:00:00,0,42\n", DisplayName = "xls: -H, a Boolean's text is its number")]
    [DataRow(new[] { "-I", "book.xls" }, "name,amount,born,stamp,ok,err\nAlice,1.0,2023-01-01,2023-01-01 18:00:00,True,7\nZo\u00e9,2.5,2023-03-15,2023-03-15 12:00:00,False,42\n", DisplayName = "xls: -I, but a column of Booleans becomes True and False first")]
    [DataRow(new[] { "-K", "1", "book.xls" }, "Alice,1.0,44927.0,44927.75,1,7\nZo\u00e9,2.5,2023-03-15,2023-03-15T12:00:00,False,42\n", DisplayName = "xls: -K 1, the names are str() of the second row's raw values")]
    [DataRow(new[] { "-l", "people.dbf" }, "line_number,NAME,AGE,BORN,PAID,RATE\n1,Alice,30,1990-01-15,True,1.5\n2,Zo\u00e9,4,,False,\n", DisplayName = "dbf with -l")]
    [DataRow(new[] { "people.dbf" }, DbfFixture.PeopleCsv, DisplayName = "dbf: a cp1252 table, a deleted record left out")]
    [DataRow(new[] { "-f", "dbf", "-I", "-H", "people.dbf" }, DbfFixture.PeopleCsv, DisplayName = "dbf: no option changes agate's default TypeTester")]
    public void Run_BinaryFormat_WritesTheCsv(string[] arguments, string expectedOutput)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-", false, "book_0.csv", "book_1.csv", DisplayName = "--write-sheets - writes every sheet by index")]
    [DataRow("-", true, "book_Data.csv", "book_Second.csv", DisplayName = "--use-sheet-names names the files by sheet")]
    public void Run_WriteSheets_WritesEachSheetBesideTheInput(string writeSheets, bool useSheetNames, string firstFile, string secondFile)
    {
        string[] arguments = useSheetNames ? ["--write-sheets", writeSheets, "--use-sheet-names", "book.xlsx"] : ["--write-sheets", writeSheets, "book.xlsx"];

        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, TextReader.Null, In2csvRunner.BinaryFiles, out IReadOnlyDictionary<string, string> files);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(XlsxFixture.DataCsv, output);
        Assert.AreEqual(Lines(XlsxFixture.DataCsv), files[firstFile]);
        Assert.AreEqual(Lines(XlsxFixture.SecondCsv), files[secondFile]);
        Assert.HasCount(2, files);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--write-sheets", "-", "book.xls" }, "book_0.csv", "book_1.csv", DisplayName = "xls: --write-sheets - writes every sheet by index")]
    [DataRow(new[] { "--write-sheets", "-", "--use-sheet-names", "book.xls" }, "book_Data.csv", "book_Second.csv", DisplayName = "xls: --use-sheet-names names the files by sheet")]
    [DataRow(new[] { "--write-sheets", "Data,1", "book.xls" }, "book_0.csv", "book_1.csv", DisplayName = "xls: --write-sheets with a name and an index")]
    public void Run_WriteSheetsOfAnXls_WritesEachSheetBesideTheInput(string[] arguments, string firstFile, string secondFile)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, TextReader.Null, In2csvRunner.BinaryFiles, out IReadOnlyDictionary<string, string> files);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(XlsFixture.DataCsv, output);
        Assert.AreEqual(0, exitCode);
        Assert.HasCount(2, files);
        Assert.AreEqual(Lines(XlsFixture.DataCsv), files[firstFile]);
        Assert.AreEqual(Lines(XlsFixture.SecondCsv), files[secondFile]);
    }

    [TestMethod]
    public void Run_WriteSheetsListingASheetTwice_KeepsItsFirstPlace()
    {
        (int exitCode, _, _) = In2csvRunner.Run(["--write-sheets", "1,Data,1", "book.xlsx"], TextReader.Null, In2csvRunner.BinaryFiles, out IReadOnlyDictionary<string, string> files);

        Assert.AreEqual(Lines(XlsxFixture.SecondCsv), files["book_0.csv"]);
        Assert.AreEqual(Lines(XlsxFixture.DataCsv), files["book_1.csv"]);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_XlsxOnStandardInput_ReadsItsBytesOnceAndWritesStdinFiles()
    {
        (int exitCode, string output, string error) = In2csvRunner.RunWithBytes(["-f", "xlsx", "--write-sheets", "0"], XlsxFixture.Book, out IReadOnlyDictionary<string, string> files);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(XlsxFixture.DataCsv, output);
        Assert.AreEqual(Lines(XlsxFixture.DataCsv), files["stdin_0.csv"]);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--sheet", "Missing", "book.xlsx" }, "", "KeyError: 'Worksheet Missing does not exist.'\n", DisplayName = "--sheet names no sheet (openpyxl's Workbook.__getitem__)")]
    [DataRow(new[] { "--sheet", "Missing", "book.xls" }, "", "XLRDError: No sheet named <'Missing'>\n", DisplayName = "xls: --sheet names no sheet")]
    [DataRow(new[] { "--write-sheets", "7", "book.xls" }, XlsFixture.DataCsv, "IndexError: list index out of range\n", DisplayName = "xls: --write-sheets with an index past the sheets")]
    [DataRow(new[] { "--write-sheets", "5", "book.xlsx" }, XlsxFixture.DataCsv, "IndexError: list index out of range\n", DisplayName = "--write-sheets with an index past the worksheets")]
    [DataRow(new[] { "-f", "dbf" }, "", "DBFNotFound: could not find file '<stdin>'\n", DisplayName = "dbf from standard input: dbfread looks for a file named <stdin>")]
    [DataRow(new[] { "-f", "xlsx", "-n" }, "", "BadZipFile: File is not a zip file\n", DisplayName = "Standard input that is not a workbook, read as UTF-8 text")]
    [DataRow(new[] { "--write-sheets", "-", "people.dbf" }, DbfFixture.PeopleCsv, "BadZipFile: File is not a zip file\n", DisplayName = "--write-sheets - asks openpyxl for a dbf's sheets")]
    public void Run_BinaryFormatError_ExitsOneWithTheHandlersText(string[] arguments, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, "PK");

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_DbfWithAMemoField_ReadsTheMemoFileBesideIt()
    {
        byte[] table = DbfFixture.Table(0x83, 0x03, [("NOTE", 'M', 10, 0)], ["          1"]);
        Dictionary<string, byte[]> files = new(StringComparer.Ordinal) { ["memo.dbf"] = table, ["memo.dbt"] = [.. new byte[512], .. "a note"u8, 0x1A] };

        (int exitCode, string output, string error) = In2csvRunner.Run(["memo.dbf"], TextReader.Null, files, out _);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("NOTE\na note\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_DbfWithoutItsMemoFile_RaisesMissingMemoFile()
    {
        byte[] table = DbfFixture.Table(0x83, 0x03, [("NOTE", 'M', 10, 0)], ["          1"]);

        (int exitCode, _, string error) = In2csvRunner.Run(["memo.dbf"], TextReader.Null, new Dictionary<string, byte[]> { ["memo.dbf"] = table }, out _);

        Assert.AreEqual("MissingMemoFile: missing memo file for memo.dbf\n", error);
        Assert.AreEqual(1, exitCode);
    }
    [TestMethod]
    public void Run_WriteSheetsThroughTheFileSystem_CreatesTheFilesBesideTheInput()
    {
        string directory = Directory.CreateTempSubdirectory("snip-in2csv-").FullName;
        try
        {
            string book = Path.Combine(directory, "book.xlsx");
            File.WriteAllBytes(book, XlsxFixture.Book);
            using StringWriter output = new();
            using StringWriter error = new();

            int exitCode = In2csvTool.Run(["--write-sheets", "Second", book], TextReader.Null, output, error);

            Assert.AreEqual(Lines(XlsxFixture.SecondCsv), File.ReadAllText(Path.Combine(directory, "book_0.csv")));
            Assert.AreEqual(0, exitCode);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    public void Run_WriteSheetsOfAnXlsWhereFilesMayNotBeWritten_IsRefusedAndWritesNone()
    {
        string directory = Directory.CreateTempSubdirectory("snip-in2csv-").FullName;
        try
        {
            string book = Path.Combine(directory, "book.xls");
            File.WriteAllBytes(book, XlsFixture.Book);
            using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

            Assert.ThrowsExactly<SideEffectRefusedException>(() => In2csvTool.Run(["--write-sheets", "-", book], TextReader.Null, TextWriter.Null, TextWriter.Null));

            Assert.HasCount(1, Directory.GetFiles(directory));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
