namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>
/// csvlook's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvlook.py</c>, <c>csvkit/cli.py</c> and
/// <c>tests/test_utilities/test_csvlook.py</c>, agate 1.14.2's <c>agate/table/from_csv.py</c> and
/// <c>agate/table/print_table.py</c>, and Babel 2.17.0's <c>babel/numbers.py</c>, since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class CsvlookToolTests
{
    [TestMethod]
    [DataRow(new[] { "examples/test_utf8.csv" }, "| foo | bar | baz |\n| --- | --- | --- |\n|   1 |   2 | 3   |\n|   4 |   5 | \u02A4   |\n", DisplayName = "test_runs: numbers right, text left (print_table.py lines 129-133)")]
    [DataRow(new[] { "-e", "latin1", "examples/test_latin1.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | \u00A9 |\n", DisplayName = "test_encoding: -e")]
    [DataRow(new[] { "--encoding", "latin1", "examples/test_latin1.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | \u00A9 |\n", DisplayName = "--encoding")]
    [DataRow(new[] { "examples/dummy3.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n| True | 4 | 5 |\n", DisplayName = "test_simple: 1 is a Boolean before a Number (cli.py lines 371-387)")]
    [DataRow(new[] { "examples/blanks.csv" }, "| a | b | c | d | e | f |\n| - | - | - | - | - | - |\n|   |   |   |   |   |   |\n", DisplayName = "test_no_blanks: the default null values print empty")]
    [DataRow(new[] { "--blanks", "examples/blanks.csv" }, "| a | b  | c   | d    | e    | f |\n| - | -- | --- | ---- | ---- | - |\n|   | NA | N/A | NONE | NULL | . |\n", DisplayName = "test_blanks: --blanks")]
    [DataRow(new[] { "--no-header-row", "examples/no_header_row3.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | 6 |\n", DisplayName = "test_no_header_row: letter names, warning ignored (cli.py lines 143-144)")]
    [DataRow(new[] { "-H", "examples/no_header_row3.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | 6 |\n", DisplayName = "-H")]
    [DataRow(new[] { "examples/test_utf8_bom.csv" }, "| foo | bar | baz |\n| --- | --- | --- |\n|   1 |   2 | 3   |\n|   4 |   5 | \u02A4   |\n", DisplayName = "test_unicode_bom: utf-8-sig drops the BOM")]
    [DataRow(new[] { "--linenumbers", "examples/dummy3.csv" }, "| line_numbers |    a | b | c |\n| ------------ | ---- | - | - |\n|            1 | True | 2 | 3 |\n|            2 | True | 4 | 5 |\n", DisplayName = "test_linenumbers")]
    [DataRow(new[] { "-l", "-H", "examples/no_header_row3.csv" }, "| a | b | c | d |\n| - | - | - | - |\n| 1 | 1 | 2 | 3 |\n| 2 | 4 | 5 | 6 |\n", DisplayName = "-l with -H numbers from 1 (csv_py3.py Reader)")]
    [DataRow(new[] { "--no-inference", "examples/dummy3.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 1 | 4 | 5 |\n", DisplayName = "test_no_inference: every column Text, left-justified")]
    [DataRow(new[] { "-I", "examples/dummy3.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 1 | 4 | 5 |\n", DisplayName = "-I")]
    [DataRow(new[] { "examples/sniff_limit.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "test_sniff_limit_no_limit: the sniffer finds ;")]
    [DataRow(new[] { "--snifflimit", "0", "examples/sniff_limit.csv" }, "| a;b;c |\n| ----- |\n| 1;2;3 |\n", DisplayName = "test_sniff_limit_zero_limit")]
    [DataRow(new[] { "-y", "-1", "examples/sniff_limit.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "-y -1 sniffs the whole file (csvlook.py line 48)")]
    [DataRow(new[] { "-y", "-5", "examples/sniff_limit.csv" }, "| a;b;c |\n| ----- |\n| 1;2;3 |\n", DisplayName = "-y below -1 sniffs nothing (from_csv.py line 82)")]
    [DataRow(new[] { "--max-rows", "0", "examples/dummy.csv" }, "| a | b | c |\n| - | - | - |\n", DisplayName = "test_max_rows: row_limit reads no rows")]
    [DataRow(new[] { "--max-rows", "1", "examples/dummy3.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "--max-rows reads only that many rows, so no ellipsis row")]
    [DataRow(new[] { "--max-columns", "1", "examples/dummy.csv" }, "|    a | ... |\n| ---- | --- |\n| True | ... |\n", DisplayName = "test_max_columns")]
    [DataRow(new[] { "--max-columns", "0", "examples/dummy.csv" }, "| ... |\n| --- |\n| ... |\n", DisplayName = "--max-columns 0")]
    [DataRow(new[] { "--max-columns", "-1", "examples/dummy.csv" }, "|   a | b | ... |\n| --- | - | --- |\n| ... |\n", DisplayName = "--max-columns -1 slices names from the end and breaks every row at once")]
    [DataRow(new[] { "--max-column-width", "1", "examples/dummy.csv" }, "|     a | b | c |\n| ----- | - | - |\n| Tr... | 2 | 3 |\n", DisplayName = "test_max_column_width: v[:1 - 3] counts from the end")]
    [DataRow(new[] { "--max-column-width", "4", "examples/test_utf8.csv" }, "| foo | bar | baz |\n| --- | --- | --- |\n|   1 |   2 | 3   |\n|   4 |   5 | \u02A4   |\n", DisplayName = "--max-column-width wider than every value")]
    [DataRow(new[] { "--max-column-width", "5", "-H", "-I", "examples/no_header_row3.csv" }, "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | 6 |\n", DisplayName = "--max-column-width with short names")]
    [DataRow(new[] { "-K", "1", "-H", "examples/dummy.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "-K skips lines before sniffing")]
    [DataRow(new[] { "--skip-lines", "1", "examples/dummy3.csv" }, "|    1 | 2 | 3 |\n| ---- | - | - |\n| True | 4 | 5 |\n", DisplayName = "--skip-lines")]
    [DataRow(new[] { "--add-bom", "examples/dummy.csv" }, "\uFEFF|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "--add-bom (cli.py lines 138-139)")]
    [DataRow(new[] { "--zero", "-v", "examples/dummy.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "--zero and -v change nothing csvlook prints")]
    [DataRow(new[] { "-z", "5", "examples/dummy.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", DisplayName = "-z within the limit")]
    public void Run_Files_PrintsTheTable(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--max-precision", "0", "examples/test_precision.csv" }, "|  a |\n| -- |\n| 1\u2026 |\n", DisplayName = "test_max_precision: cut to 0 places, then the number ellipsis")]
    [DataRow(new[] { "--no-number-ellipsis", "examples/test_precision.csv" }, "|     a |\n| ----- |\n| 1.235 |\n", DisplayName = "test_no_number_ellipsis: 3 places by default, half-even")]
    [DataRow(new[] { "examples/test_precision.csv" }, "|      a |\n| ------ |\n| 1.235\u2026 |\n", DisplayName = "The default precision 3 with the ellipsis (csvlook.py line 42)")]
    [DataRow(new[] { "--max-precision", "0", "--no-number-ellipsis", "examples/test_precision.csv" }, "| a |\n| - |\n| 1 |\n", DisplayName = "test_max_precision_no_number_ellipsis")]
    [DataRow(new[] { "--max-precision", "9", "examples/test_precision.csv" }, "|        a |\n| -------- |\n| 1.234567 |\n", DisplayName = "--max-precision above the column's places")]
    public void Run_OneColumnFile_PrintsAfterTheSniffWarning(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(arguments);

        Assert.AreEqual(CsvlookRunner.SniffWarning, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], "a,b,c\n1,2,3\n4,5,6\n", "| a | b | c |\n| - | - | - |\n| 1 | 2 | 3 |\n| 4 | 5 | 6 |\n", DisplayName = "test_stdin")]
    [DataRow(new[] { "-" }, "n,t\n1234.5,x\n-2,\n", "|       n | t |\n| ------- | - |\n| 1,234.5 | x |\n|    -2.0 |   |\n", DisplayName = "Numbers are grouped and share the column's places (utils.py lines 119-166)")]
    [DataRow(new[] { "-" }, "n,m\n0.00001,1.10\n-0,2\n", "|       n |   m |\n| ------- | --- |\n|  0.000\u2026 | 1.1 |\n| -0.000\u2026 | 2.0 |\n", DisplayName = "Precision is counted after normalize(); negative zero keeps its sign")]
    [DataRow(new[] { "-" }, "n,m\nInfinity,NaN\n-inf,1.5\n", "|         n |     m |\n| --------- | ----- |\n|  Infinity | NaN.0 |\n| -Infinity |   1.5 |\n", DisplayName = "An infinity prints with str(); NaN goes through format_decimal and gets the places")]
    [DataRow(new[] { "-" }, "d,t,b\n2020-01-02,2020-01-02 03:04:05,false\n", "|          d |                   t |     b |\n| ---------- | ------------------- | ----- |\n| 2020-01-02 | 2020-01-02 03:04:05 | False |\n", DisplayName = "Dates, date-times and booleans print with str()")]
    [DataRow(new[] { "-" }, "a,b\n\"x\ny\",\n", "| a   | b |\n| --- | - |\n| x\u21B5y |   |\n", DisplayName = "A newline in text prints as \u21B5 (print_table.py line 104)")]
    [DataRow(new[] { "-" }, "a,b\nhello,1\n", "| a     |    b |\n| ----- | ---- |\n| hello | True |\n", DisplayName = "Booleans and text")]
    [DataRow(new[] { "-y", "0" }, "a,b\n1\n", "|    a | b |\n| ---- | - |\n| True |   |\n", DisplayName = "A short row is padded with None")]
    [DataRow(new[] { "--null-value", "x", "-" }, "a,b\nx,z\n", "| a | b |\n| - | - |\n|   | z |\n", DisplayName = "--null-value")]
    [DataRow(new[] { "--date-format", "%d/%m/%Y", "-" }, "a,b\n02/01/2020,x\n", "|          a | b |\n| ---------- | - |\n| 2020-01-02 | x |\n", DisplayName = "--date-format")]
    [DataRow(new[] { "--datetime-format", "%d/%m/%Y %H", "-" }, "a,b\n02/01/2020 03,x\n", "|                   a | b |\n| ------------------- | - |\n| 2020-01-02 03:00:00 | x |\n", DisplayName = "--datetime-format")]
    [DataRow(new[] { "--no-leading-zeroes", "-" }, "a,b\n0123,x\n", "| a    | b |\n| ---- | - |\n| 0123 | x |\n", DisplayName = "--no-leading-zeroes")]
    [DataRow(new[] { "-L", "en_US", "-" }, "a,b\n\"1,000\",x\n", "|     a | b |\n| ----- | - |\n| 1,000 | x |\n", DisplayName = "-L en_US")]
    [DataRow(new[] { "--locale", "en_US", "-" }, "a,b\n2.5,x\n", "|   a | b |\n| --- | - |\n| 2.5 | x |\n", DisplayName = "--locale en_US")]
    [DataRow(new[] { "-d", ";", "-y", "0" }, "a;b\nx;z\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "-d")]
    [DataRow(new[] { "--delimiter", "|" }, "a|b\nx|z\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "--delimiter overrides the sniffed one")]
    [DataRow(new[] { "-t", "-y", "0" }, "a\tb\nx\tz\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "-t")]
    [DataRow(new[] { "--tabs" }, "a\tb\nx\tz\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "--tabs")]
    [DataRow(new[] { "-q", "'" }, "a,b\n'x,y',z\n", "| a   | b |\n| --- | - |\n| x,y | z |\n", DisplayName = "-q")]
    [DataRow(new[] { "--quotechar", "'", "-y", "0" }, "a,b\n'x,y',z\n", "| a   | b |\n| --- | - |\n| x,y | z |\n", DisplayName = "--quotechar")]
    [DataRow(new[] { "-u", "3" }, "a,b\n\"x\",z\n", "| a   | b |\n| --- | - |\n| \"x\" | z |\n", DisplayName = "-u 3 overrides the sniffed quoting")]
    [DataRow(new[] { "--quoting", "2", "-y", "0" }, "\"a\",\"b\"\n1,\"x\"\n", "| a | b |\n| - | - |\n| 1 | x |\n", DisplayName = "--quoting 2 reads a float, cast through its repr (1.0 normalizes to 0 places)")]
    [DataRow(new[] { "-b", "-p", "\\", "-y", "0" }, "a,b\n\"x\\\"y\",z\n", "| a   | b |\n| --- | - |\n| x\"y | z |\n", DisplayName = "-b and -p")]
    [DataRow(new[] { "--no-doublequote", "--escapechar", "\\", "-y", "0" }, "a,b\n\"x\\\"y\",z\n", "| a   | b |\n| --- | - |\n| x\"y | z |\n", DisplayName = "--no-doublequote and --escapechar")]
    [DataRow(new[] { "-S", "-y", "0" }, "a, b\nx, z\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "-S")]
    [DataRow(new[] { "--skipinitialspace", "-y", "0" }, "a, b\nx, z\n", "| a | b |\n| - | - |\n| x | z |\n", DisplayName = "--skipinitialspace")]
    public void Run_StandardInput_PrintsTheTable(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(arguments, input);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_SkipLinesOnSmallStandardInput_SniffsNothingAndReadsCommas()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(["-K", "1"], "# note\na;b\nx;z\n");

        Assert.AreEqual("| a;b |\n| --- |\n| x;z |\n", output);
        Assert.AreEqual(CsvlookRunner.SniffWarning, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_SkipLinesOnLargeStandardInput_SniffsPastTheFirstChunk()
    {
        string input = "# note\na;b\n" + string.Concat(Enumerable.Repeat("x;z\n", 3000));

        (int exitCode, string output, string error) = CsvlookRunner.Run(["-K", "1"], input);

        Assert.StartsWith("| a | b |\n| - | - |\n| x | z |\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_EmptyInput_PrintsAnEmptyTableAfterTheSniffWarning()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run([]);

        Assert.AreEqual("||\n|  |\n", output);
        Assert.AreEqual(CsvlookRunner.SniffWarning, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_EmptyHeaderRow_WarnsAndNamesColumnsByLetter()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(["-y", "0"], "\nx,z\n");

        Assert.AreEqual("| a | b |\n| - | - |\n| x | z |\n", output);
        Assert.AreEqual("agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a', 'b')\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_EmptyAndDuplicateNames_WarnsForEach()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(["-y", "0"], ",a,a\n1,2,3\n");

        Assert.AreEqual("|    a | a_2 | a_3 |\n| ---- | --- | --- |\n| True |   2 |   3 |\n", output);
        Assert.AreEqual(
            "agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n"
            + "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\n"
            + "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_3\".\n  warn_duplicate_column(new_value, final_value)\n",
            error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-y", "0" }, "a\n1,2\n", "ValueError: Row 0 has 2 values, but Table only has 1 columns.\n", DisplayName = "A row wider than the header (table/__init__.py lines 123-126)")]
    [DataRow(new[] { "--max-rows", "-1", "-y", "0" }, "a\n1\n", "ValueError: Stop argument for islice() must be None or an integer: 0 <= x <= sys.maxsize.\n", DisplayName = "A negative --max-rows (from_csv.py line 101)")]
    [DataRow(new[] { "--max-precision", "-1", "-y", "0" }, "a\n2\n", "IndexError: string index out of range\n", DisplayName = "A negative --max-precision (babel _format_frac)")]
    [DataRow(new[] { "-y", "0" }, "a\n1E+30\n", "InvalidOperation: [<class 'decimal.InvalidOperation'>]\n", DisplayName = "A number quantize cannot hold in 28 digits")]
    [DataRow(new[] { "-u", "2", "-y", "0" }, "1,\"b\"\n2,\"x\"\n", "ValueError: Column names must be strings or None.\n", DisplayName = "A float header name (utils.py line 276)")]
    [DataRow(new[] { "-L", "de_DE", "-y", "0" }, "a\n1\n", "NotSupportedException: The number symbols of locale 'de_DE' are not ported yet (BL-208).\n", DisplayName = "-L with a locale not yet ported (BL-208)")]
    public void Run_Exception_ReportsItAndExitsOne(string[] arguments, string input, string expectedError)
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(arguments, input);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FieldOverTheLimit_ReportsAgatesFieldSizeLimitError()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(["-z", "2", "-y", "0"], "abc\n");

        Assert.AreEqual(string.Empty, output);
        Assert.EndsWith(": CSV contains a field longer than the maximum length of 2 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_MissingFile_ReportsFileNotFoundError()
    {
        (int exitCode, _, string error) = CsvlookRunner.Run(["missing.csv"]);

        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_TerminalWithoutFile_ArgparseErrorExitsTwo()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run([], standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: csvlook ", error);
        Assert.EndsWith("\ncsvlook: error: You must provide an input file or piped data.\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalWithFile_ReadsTheFile()
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run(["examples/dummy.csv"], standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("--max-rows", "--max-rows", DisplayName = "--max-rows")]
    [DataRow("--max-columns", "--max-columns", DisplayName = "--max-columns")]
    [DataRow("--max-column-width", "--max-column-width", DisplayName = "--max-column-width")]
    [DataRow("--max-precision", "--max-precision", DisplayName = "--max-precision")]
    [DataRow("--snifflimit", "-y/--snifflimit", DisplayName = "--snifflimit")]
    public void Run_IntOptionNotAnInteger_ArgparseErrorExitsTwo(string option, string named)
    {
        (int exitCode, _, string error) = CsvlookRunner.Run([option, "x", "examples/dummy.csv"]);

        Assert.EndsWith($"\ncsvlook: error: argument {named}: invalid int value: 'x'\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow("-V", DisplayName = "-V")]
    [DataRow("--version", DisplayName = "--version")]
    public void Run_Version_PrintsCsvlook220(string option)
    {
        (int exitCode, string output, string error) = CsvlookRunner.Run([option]);

        Assert.AreEqual("csvlook 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_PrintsUsageWithEveryOption()
    {
        (int exitCode, string output, _) = CsvlookRunner.Run(["-h"]);

        Assert.StartsWith("usage: csvlook [-h]", output);
        Assert.Contains("Render a CSV file in the console as a Markdown-compatible, fixed-width table.", output);
        Assert.Contains("--max-column-width MAX_COLUMN_WIDTH", output);
        Assert.Contains("--no-number-ellipsis", output);
        Assert.Contains("--blanks", output);
        Assert.Contains("--locale", output);
        Assert.Contains("-y, --snifflimit SNIFF_LIMIT", output);
        Assert.Contains("-I, --no-inference", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_NullStandardInput_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvlookTool.Run([], null!, TextWriter.Null, TextWriter.Null));
    }
}
