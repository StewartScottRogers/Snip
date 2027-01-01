namespace Snip.Csvkit.Csvformat.UnitTests;

/// <summary>
/// csvformat's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvformat.py</c> (<c>add_arguments</c>,
/// <c>_extract_csv_writer_kwargs</c>, <c>main</c>) and CPython 3.14's <c>Modules/_csv.c</c> writer, since no csvkit
/// binary runs in a lane (ADR-0066).
/// </summary>
[TestClass]
public sealed class CsvformatToolTests
{
    [TestMethod]
    public void NoOptionsRewritesTheInputAsMinimallyQuotedCsvWithNewlines()
    {
        // main: writer.writerows(reader); agate's writer defaults lineterminator to "\n".
        (int exitCode, string output, string error) = CsvformatRunner.Run(["data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(CsvformatRunner.Fixture, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void StandardInputIsReadWithoutAFileOperand()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run([], "a,b\r\n1,2\r\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\n1,2\n", output);
    }

    [TestMethod]
    public void SkipHeaderDropsTheFirstRow()
    {
        // -E: next(reader) before writerows.
        (int exitCode, string output, _) = CsvformatRunner.Run(["-E", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1,\"x,y\",3\n4,\"say \"\"hi\"\"\",6\n", output);
    }

    [TestMethod]
    public void OutDelimiterSetsTheOutputDelimiterAndUnquotesFieldsThatNoLongerNeedIt()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-D", "|", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a|b|c\n1|x,y|3\n4|\"say \"\"hi\"\"\"|6\n", output);
    }

    [TestMethod]
    public void AnEmptyOutDelimiterIsIgnored()
    {
        // elif self.args.out_delimiter: an empty string is false.
        (int exitCode, string output, _) = CsvformatRunner.Run(["-D", string.Empty, "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(CsvformatRunner.Fixture, output);
    }

    [TestMethod]
    public void OutTabsOverridesOutDelimiter()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-T", "-D", "|", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\tb\tc\n1\tx,y\t3\n4\t\"say \"\"hi\"\"\"\t6\n", output);
    }

    [TestMethod]
    public void OutAsvUsesTheUnitAndRecordSeparatorsOverTabsDelimiterAndLineTerminator()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["--out-asv", "-T", "-D", "|", "-M", "X", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\u001fb\u001fc\u001e1\u001fx,y\u001f3\u001e4\u001f\"say \"\"hi\"\"\"\u001f6\u001e", output);
    }

    [TestMethod]
    public void OutLineTerminatorEndsEachRecord()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-M", "\r\n", "-E", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1,\"x,y\",3\r\n4,\"say \"\"hi\"\"\",6\r\n", output);
    }

    [TestMethod]
    public void OutQuotecharQuotesWithTheGivenCharacter()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-Q", "'", "-E", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1,'x,y',3\n4,say \"hi\",6\n", output);
    }

    [TestMethod]
    public void OutQuotingOneQuotesEveryField()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["--out-quoting", "1"], "a,b\n1,2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"a\",\"b\"\n\"1\",\"2\"\n", output);
    }

    [TestMethod]
    public void OutQuotingFourQuotesEveryStringField()
    {
        // QUOTE_STRINGS: every field read is a string.
        (int exitCode, string output, _) = CsvformatRunner.Run(["-U", "4"], "a,b\n1,\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"a\",\"b\"\n\"1\",\"\"\n", output);
    }

    [TestMethod]
    public void OutQuotingThreeWithAnEscapecharEscapesTheDelimiterAndQuote()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-U", "3", "-P", "\\", "-E", "data.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1,x\\,y,3\n4,say \\\"hi\\\",6\n", output);
    }

    [TestMethod]
    public void OutQuotingThreeWithoutAnEscapecharEndsWithTheCsvError()
    {
        // _csv.c join_append_data: "need to escape, but no escapechar set"; the handler prints the unqualified type.
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-U", "3", "-E", "data.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("Error: need to escape, but no escapechar set\n", error);
    }

    [TestMethod]
    public void OutNoDoublequoteWithAnEscapecharEscapesTheQuoteInsteadOfDoublingIt()
    {
        // _csv.c: a quotechar with doublequote off is escaped, and does not by itself make the field quoted.
        (int exitCode, string output, _) = CsvformatRunner.Run(["-B", "-P", "\\"], "a\n\"say \"\"hi\"\"\"\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\nsay \\\"hi\\\"\n", output);
    }

    [TestMethod]
    public void OutNoDoublequoteWithoutAnEscapecharEndsWithTheCsvError()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["--out-no-doublequote"], "a\n\"say \"\"hi\"\"\"\n");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("a\n", output);
        Assert.AreEqual("Error: need to escape, but no escapechar set\n", error);
    }

    [TestMethod]
    public void AnOutQuotingOutsideTheChoicesIsAnArgumentError()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-U", "9"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "usage: csvformat [-h]");
        StringAssert.EndsWith(error, "csvformat: error: argument -U/--out-quoting: invalid choice: '9' (choose from '0', '1', '2', '3', '4', '5')\n");
    }

    [TestMethod]
    public void AnOutQuotingThatIsNotAnIntegerIsAnArgumentError()
    {
        (int exitCode, _, string error) = CsvformatRunner.Run(["-U", "x"]);

        Assert.AreEqual(2, exitCode);
        StringAssert.EndsWith(error, "csvformat: error: argument -U/--out-quoting: invalid int value: 'x'\n");
    }

    [TestMethod]
    public void TheBlanksGroupIsOverriddenSoBlanksIsAnUnknownArgument()
    {
        // override_flags = ['I'].
        (int exitCode, _, string error) = CsvformatRunner.Run(["--blanks"]);

        Assert.AreEqual(2, exitCode);
        StringAssert.EndsWith(error, "csvformat: error: unrecognized arguments: --blanks\n");
    }

    [TestMethod]
    public void AnOutDelimiterLongerThanOneCharacterEndsWithTheTypeError()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-D", "ab", "data.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("TypeError: \"delimiter\" must be a unicode character, not a string of length 2\n", error);
    }

    [TestMethod]
    public void VersionPrintsTheToolNameAndCsvkitVersion()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvformat 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void HelpListsTheOutputOptions()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["--help"]);

        Assert.AreEqual(0, exitCode);
        StringAssert.StartsWith(output, "usage: csvformat [-h]");
        StringAssert.Contains(output, "Convert a CSV file to a custom output format.");
        StringAssert.Contains(output, "-M, --out-lineterminator OUT_LINETERMINATOR");
    }

    [TestMethod]
    public void NoHeaderRowWritesLetterHeadersFirst()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-H"], "1,2,3\n4,5,6\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,2,3\n4,5,6\n", output);
    }

    [TestMethod]
    public void NoHeaderRowWithSkipHeaderDropsOnlyTheLetterHeaders()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-H", "-E"], "1,2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("1,2\n", output);
    }

    [TestMethod]
    public void NoHeaderRowOnAnEmptyInputEndsWithStopIteration()
    {
        // _row = next(reader) on an empty reader; the handler writes "StopIteration: " and its empty message.
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-H"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("StopIteration: \n", error);
    }

    [TestMethod]
    public void SkipHeaderOnAnEmptyInputEndsWithStopIteration()
    {
        (int exitCode, _, string error) = CsvformatRunner.Run(["-E"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("StopIteration: \n", error);
    }

    [TestMethod]
    public void AnEmptyInputWritesNothing()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run([]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void LineNumbersPutsALineNumberColumnFirst()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-l"], "a,b\n1,2\n3,4\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("line_number,a,b\n1,1,2\n2,3,4\n", output);
    }

    [TestMethod]
    public void LineNumbersWithSkipHeaderNamesTheColumnOnTheFirstRowWritten()
    {
        // agate's writer numbers the rows it writes, so the first data row gets the line_number header.
        (int exitCode, string output, _) = CsvformatRunner.Run(["-l", "-E"], "a,b\n1,2\n3,4\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("line_number,1,2\n1,3,4\n", output);
    }

    [TestMethod]
    public void SkipLinesDropsLinesBeforeTheHeader()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-K", "1"], "# comment\na,b\n1,2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\n1,2\n", output);
    }

    [TestMethod]
    public void InputDialectOptionsReadTheInput()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-d", ";", "-q", "'"], "a;b\n'x;y';2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\nx;y,2\n", output);
    }

    [TestMethod]
    public void TabsReadsTabDelimitedInput()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["-t"], "a\tb\n1,5\t2\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\n\"1,5\",2\n", output);
    }

    [TestMethod]
    public void AddBomWritesTheByteOrderMarkFirst()
    {
        (int exitCode, string output, _) = CsvformatRunner.Run(["--add-bom"], "a\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\uFEFFa\n", output);
    }

    [TestMethod]
    public void AMissingFileEndsWithFileNotFoundError()
    {
        (int exitCode, _, string error) = CsvformatRunner.Run(["missing.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", error);
    }

    [TestMethod]
    public void VerboseReportsTheQualifiedExceptionType()
    {
        (int exitCode, _, string error) = CsvformatRunner.Run(["-v", "-U", "3", "-E", "data.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual("_csv.Error: need to escape, but no escapechar set\n", error);
    }

    [TestMethod]
    public void ATerminalStandardInputWithoutAFileWritesTheWaitingMessage()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run([], "a\n", standardInputIsTerminal: true);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a\n", output);
        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
    }

    [TestMethod]
    public void ZeroBytesAreDroppedFromAFileAsCsvkitDrops()
    {
        // LazyFile.__next__ (cli.py line 64); measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvformatRunner.Run(["zero-bytes.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\nxy,2\n,z\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void ZeroBytesFromStandardInputAreKeptAsCsvkitKeeps()
    {
        // cli.py line 277 reads sys.stdin without LazyFile; measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvformatRunner.Run([], CsvformatRunner.ZeroBytesCsv);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(CsvformatRunner.ZeroBytesCsv, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void TheProcessOverloadRunsInTheProcessSurroundings()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvformatTool.Run(["-V"], new StringReader(string.Empty), output, error);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvformat 2.2.0\n", output.ToString());
    }
}
