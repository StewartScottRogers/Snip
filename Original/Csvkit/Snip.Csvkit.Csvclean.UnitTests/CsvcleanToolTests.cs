using System.Text;

namespace Snip.Csvkit.Csvclean.UnitTests;

/// <summary>
/// csvclean's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvclean.py</c> and <c>csvkit/cleanup.py</c>
/// (and the expectations of <c>tests/test_utilities/test_csvclean.py</c> at that tag), since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class CsvcleanToolTests
{
    private const string BadErrors =
        "line_number,msg,column_a,column_b,column_c\n" +
        "1,\"Expected 3 columns, found 4 columns\",1,27,,I'm too long!\n" +
        "2,\"Expected 3 columns, found 2 columns\",,I'm too short!\n";

    private const string EmptyColumnsCsv = "a,b,c,,\na,,,,\n,,c,\n,,,,\n";

    private const string WrappedCsv = "id,note,n\n1,call\nback,2\n3,ok,4\n";

    [TestMethod]
    public void LengthMismatchWithOmitErrorRowsWritesTheGoodRowsAndTheErrorsAndExitsOne()
    {
        // test_simple; cleanup.py lines 117-119 and 137-138, csvclean.py lines 101-116.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--length-mismatch", "--omit-error-rows", "bad.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("column_a,column_b,column_c\n0,mixed types.... uh oh,17\n", output);
        Assert.AreEqual(BadErrors, error);
    }

    [TestMethod]
    public void LengthMismatchWithoutOmitErrorRowsKeepsEveryRowInTheOutput()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--length-mismatch", "bad.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(CsvcleanRunner.BadCsv, output);
        Assert.AreEqual(BadErrors, error);
    }

    [TestMethod]
    public void EnableAllChecksReportsLengthErrors()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["-a", "bad.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(CsvcleanRunner.BadCsv, output);
        Assert.AreEqual(BadErrors, error);
    }

    [TestMethod]
    public void EmptyColumnsReportsColumnsEmptyInEveryRowByNameAndNumber()
    {
        // test_empty_columns; cleanup.py lines 129-133 and 147-158.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--empty-columns"], EmptyColumnsCsv);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(EmptyColumnsCsv, output);
        Assert.AreEqual("line_number,msg,a,b,c,,\n1,\"Empty columns named 'b', '', ''! Try: csvcut -C 2,4,5\",,,,,\n", error);
    }

    [TestMethod]
    public void EmptyColumnsWithZeroNumbersColumnsFromZero()
    {
        (int exitCode, _, string error) = CsvcleanRunner.Run(["--empty-columns", "--zero"], EmptyColumnsCsv);

        Assert.AreEqual(1, exitCode);
        StringAssert.Contains(error, "Try: csvcut -C 1,3,4\"", StringComparison.Ordinal);
    }

    [TestMethod]
    public void EmptyColumnsWithNoDataRowsReportsNothing()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--empty-columns"], "a,b\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void LabelPutsTheLabelColumnFirstOnStandardError()
    {
        // csvclean.py lines 105-113.
        (int exitCode, _, string error) = CsvcleanRunner.Run(["--length-mismatch", "--label", "batch 7", "bad.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(
            "label,line_number,msg,column_a,column_b,column_c\n" +
            "batch 7,1,\"Expected 3 columns, found 4 columns\",1,27,,I'm too long!\n" +
            "batch 7,2,\"Expected 3 columns, found 2 columns\",,I'm too short!\n",
            error);
    }

    [TestMethod]
    public void LabelDashNamesTheInputFile()
    {
        // csvclean.py lines 88-93: input_file.name.
        (_, _, string error) = CsvcleanRunner.Run(["--length-mismatch", "--label", "-", "bad.csv"]);

        StringAssert.StartsWith(error, "label,line_number,msg,column_a,column_b,column_c\nbad.csv,1,", StringComparison.Ordinal);
    }

    [TestMethod]
    public void LabelDashOnStandardInputIsStdin()
    {
        (_, _, string error) = CsvcleanRunner.Run(["--length-mismatch", "--label", "-"], CsvcleanRunner.BadCsv);

        StringAssert.StartsWith(error, "label,line_number,msg,column_a,column_b,column_c\nstdin,1,", StringComparison.Ordinal);
    }

    [TestMethod]
    public void AnEmptyLabelAddsNoLabelColumn()
    {
        (_, _, string error) = CsvcleanRunner.Run(["--length-mismatch", "--label", "", "bad.csv"]);

        Assert.AreEqual(BadErrors, error);
    }

    [TestMethod]
    public void HeaderNormalizeSpaceCollapsesPythonWhitespaceInTheHeaderOnly()
    {
        // cleanup.py lines 64-66: ' '.join(column_name.split()).
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--header-normalize-space"], "  a \t b ,c\u001Cd\n x  y ,2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a b,c d\n x  y ,2\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void JoinShortRowsMergesConsecutiveShortRowsWithNewlines()
    {
        // test_join_short_rows.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--omit-error-rows", "--join-short-rows"], CsvcleanRunner.JoinShortRowsCsv);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,\"cat\ndog\",c\n3,b,c\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void SeparatorJoinsShortRowsWithTheGivenText()
    {
        // test_join_short_rows_separator.
        (_, string output, _) = CsvcleanRunner.Run(["--omit-error-rows", "--join-short-rows", "--separator", "XYZ"], CsvcleanRunner.JoinShortRowsCsv);

        Assert.AreEqual("a,b,c\n1,catXYZdog,c\n3,b,c\n", output);
    }

    [TestMethod]
    public void JoinShortRowsWithoutOmitAlsoWritesTheFirstShortRow()
    {
        (_, string output, _) = CsvcleanRunner.Run(["--join-short-rows", "--separator", "+"], "a,b,c\n1,x\n2\n3,y\n");

        Assert.AreEqual("a,b,c\n1,x\n2\n1,x+2+3,y\n", output);
    }

    [TestMethod]
    public void JoinShortRowsWithLengthMismatchRaisesValueErrorAsCsvkitDoes()
    {
        // cleanup.py lines 105-107 remove the joined row's own error, never added: list.remove raises.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["-a", "--join-short-rows"], CsvcleanRunner.JoinShortRowsCsv);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("a,b,c\n1,cat\n", output);
        Assert.AreEqual("ValueError: list.remove(x): x not in list\n", error);
    }

    [TestMethod]
    [DataRow("--length-mismatch")]
    [DataRow("-a")]
    public void JoinShortRowsWithACheckStopsAfterTheFirstShortRowOfAWrappedRecord(string check)
    {
        // Measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--join-short-rows", check], WrappedCsv);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("id,note,n\n1,call\n", output);
        Assert.AreEqual("ValueError: list.remove(x): x not in list\n", error);
    }

    [TestMethod]
    public void JoinShortRowsWritesTheFirstShortRowAndThenTheJoinedRow()
    {
        // Measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--join-short-rows"], WrappedCsv);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("id,note,n\n1,call\n1,\"call\nback\",2\n3,ok,4\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    [DataRow("--length-mismatch")]
    [DataRow("-H", "--length-mismatch")]
    public void NoHeaderRowStillTakesTheFirstRowAsTheHeader(params string[] arguments)
    {
        // Measured with csvkit 2.2.0: -H is accepted and changes nothing.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(arguments, "title\na,b\n1,2\n");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("title\na,b\n1,2\n", output);
        Assert.AreEqual(
            "line_number,msg,title\n" +
            "1,\"Expected 1 columns, found 2 columns\",a,b\n" +
            "2,\"Expected 1 columns, found 2 columns\",1,2\n",
            error);
    }

    [TestMethod]
    public void FillShortRowsPadsWithEmptyFields()
    {
        // test_fill_short_rows.
        (int exitCode, string output, _) = CsvcleanRunner.Run(["--fill-short-rows"], CsvcleanRunner.JoinShortRowsCsv);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,cat,\ndog,c,\n3,b,c\n", output);
    }

    [TestMethod]
    public void FillValuePadsWithTheGivenText()
    {
        // test_fill_short_rows_separator.
        (_, string output, _) = CsvcleanRunner.Run(["--fill-short-rows", "--fillvalue", "XYZ"], CsvcleanRunner.JoinShortRowsCsv);

        Assert.AreEqual("a,b,c\n1,cat,XYZ\ndog,c,XYZ\n3,b,c\n", output);
    }

    [TestMethod]
    public void FillShortRowsWithLengthMismatchReportsOnlyLongRows()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["--fill-short-rows", "--length-mismatch", "bad.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("column_a,column_b,column_c\n1,27,,I'm too long!\n,I'm too short!,\n0,mixed types.... uh oh,17\n", output);
        Assert.AreEqual("line_number,msg,column_a,column_b,column_c\n1,\"Expected 3 columns, found 4 columns\",1,27,,I'm too long!\n", error);
    }

    [TestMethod]
    public void NoChecksOrFixesIsAnArgumentError()
    {
        // csvclean.py lines 50-61.
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["bad.csv"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(Usage + "csvclean: error: No checks or fixes were enabled. See available options with: csvclean --help\n", error);
    }

    [TestMethod]
    public void JoinAndFillShortRowsTogetherIsAnArgumentError()
    {
        // csvclean.py lines 63-64.
        (int exitCode, _, string error) = CsvcleanRunner.Run(["--join-short-rows", "--fill-short-rows", "bad.csv"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(Usage + "csvclean: error: The --join-short-rows and --fill-short-rows options are mutually exclusive.\n", error);
    }

    [TestMethod]
    public void VersionPrintsCsvcleanTwoTwoZero()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvclean 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void TheProcessOverloadRunsInTheProcessSurroundings()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvcleanTool.Run(["--version"], new StringReader(string.Empty), output, error);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvclean 2.2.0\n", output.ToString());
    }

    [TestMethod]
    public void LocaleIsNotACsvcleanOption()
    {
        // override_flags = ['L', 'I'] (csvclean.py line 13).
        (int exitCode, _, string error) = CsvcleanRunner.Run(["-a", "--blanks", "bad.csv"]);

        Assert.AreEqual(2, exitCode);
        StringAssert.EndsWith(error, "csvclean: error: unrecognized arguments: --blanks\n", StringComparison.Ordinal);
    }

    [TestMethod]
    public void LineNumbersNumberBothOutputs()
    {
        // _extract_csv_writer_kwargs (cli.py lines 321-330) gives both writers line_numbers.
        (_, string output, string error) = CsvcleanRunner.Run(["-l", "--length-mismatch", "--omit-error-rows", "bad.csv"]);

        Assert.AreEqual("line_number,column_a,column_b,column_c\n1,0,mixed types.... uh oh,17\n", output);
        StringAssert.StartsWith(error, "line_number,line_number,msg,column_a,column_b,column_c\n1,1,\"Expected", StringComparison.Ordinal);
    }

    [TestMethod]
    public void TabsSkipLinesAndNoHeaderRowShapeTheInput()
    {
        // -K skips lines before the header; -H changes nothing in csvclean, which always reads a header row.
        (int exitCode, string output, _) = CsvcleanRunner.Run(["-t", "-K", "1", "-H", "--fill-short-rows"], "# comment\na\tb\n1\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\n1,\n", output);
    }

    [TestMethod]
    public void AddBomWritesTheByteOrderMarkFirst()
    {
        (_, string output, _) = CsvcleanRunner.Run(["--add-bom", "--fill-short-rows"], "a\n1\n");

        Assert.AreEqual("\uFEFFa\n1\n", output);
    }

    [TestMethod]
    public void EncodingDecodesTheFile()
    {
        Dictionary<string, byte[]> files = new() { ["latin.csv"] = Encoding.Latin1.GetBytes("caf\u00e9\nx\n") };

        (_, string output, _) = CsvcleanRunner.Run(["-e", "latin-1", "--fill-short-rows", "latin.csv"], files: files);

        Assert.AreEqual("caf\u00e9\nx\n", output);
    }

    [TestMethod]
    public void AFileNotInTheEncodingPrintsTheEncodingHint()
    {
        Dictionary<string, byte[]> files = new() { ["bad.csv"] = [0x61, 0xFF, 0x0A] };

        (int exitCode, _, string error) = CsvcleanRunner.Run(["-a", "bad.csv"], files: files);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", error);
    }

    [TestMethod]
    public void AMissingFileIsAFileNotFoundError()
    {
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["-a", "missing.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", error);
    }

    [TestMethod]
    public void VerboseNamesTheQualifiedExceptionType()
    {
        Dictionary<string, byte[]> files = new() { ["x.csv.gz"] = "ab"u8.ToArray() };

        (int exitCode, _, string error) = CsvcleanRunner.Run(["-v", "-a", "x.csv.gz"], files: files);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("gzip.BadGzipFile: Not a gzipped file (b'ab')\n", error);
    }

    [TestMethod]
    public void AFieldOverTheSizeLimitEndsTheRun()
    {
        (int exitCode, _, string error) = CsvcleanRunner.Run(["-z", "3", "-a"], "a\nlonger\n");

        Assert.AreEqual(1, exitCode);
        Assert.AreNotEqual(string.Empty, error);
    }

    [TestMethod]
    public void ATerminalStandardInputWithNoFileAnnouncesTheWait()
    {
        // csvclean.py lines 47-48.
        (_, _, string error) = CsvcleanRunner.Run(["-a"], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
    }

    [TestMethod]
    public void EmptyInputWritesAnEmptyHeaderLine()
    {
        // RowChecker.__init__ catches StopIteration: column_names = [] (cleanup.py lines 63-68).
        (int exitCode, string output, string error) = CsvcleanRunner.Run(["-a"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    // CPython 3.14 argparse's usage for csvclean's parser, wrapped at the default 80 columns (argparse.py _format_usage).
    private const string Usage =
        "usage: csvclean [-h] [-d DELIMITER] [-t] [-q QUOTECHAR] [-u {0,1,2,3,4,5}]\n" +
        "                [-b] [-p ESCAPECHAR] [-z FIELD_SIZE_LIMIT] [-e ENCODING] [-S]\n" +
        "                [-H] [-K SKIP_LINES] [-v] [-l] [--add-bom] [--zero] [-V]\n" +
        "                [--length-mismatch] [--empty-columns] [-a] [--omit-error-rows]\n" +
        "                [--label LABEL] [--header-normalize-space] [--join-short-rows]\n" +
        "                [--separator SEPARATOR] [--fill-short-rows]\n" +
        "                [--fillvalue FILLVALUE]\n" +
        "                [FILE]\n";
}
