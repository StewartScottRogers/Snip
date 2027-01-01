namespace Snip.Csvkit.Csvcut.UnitTests;

/// <summary>
/// csvcut's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvcut.py</c> and <c>csvkit/cli.py</c>
/// (and <c>tests/test_utilities/test_csvcut.py</c> at that tag), since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class CsvcutToolTests
{
    [TestMethod]
    [DataRow(new[] { "people.csv" }, "id,name,age\n1,ann,30\n2,,\n3,bob,\n", DisplayName = "No options: every column, a short row's missing cell empty (csvcut.py line 53)")]
    [DataRow(new[] { "-c", "1,3", "people.csv" }, "id,age\n1,30\n2,\n3,\n", DisplayName = "-c by numbers")]
    [DataRow(new[] { "--columns", "age,id", "people.csv" }, "age,id\n30,1\n,2\n,3\n", DisplayName = "--columns by names, reordered")]
    [DataRow(new[] { "-c", "2-3", "people.csv" }, "name,age\nann,30\n,\nbob,\n", DisplayName = "-c range")]
    [DataRow(new[] { "-C", "age", "people.csv" }, "id,name\n1,ann\n2,\n3,bob\n", DisplayName = "-C excludes")]
    [DataRow(new[] { "-c", "1-3", "--not-columns", "1", "people.csv" }, "name,age\nann,30\n,\nbob,\n", DisplayName = "-c with --not-columns")]
    [DataRow(new[] { "-c", "name", "-x", "people.csv" }, "name\nann\nbob\n", DisplayName = "-x drops a row empty after cutting")]
    [DataRow(new[] { "-c", "name", "--delete-empty-rows", "people.csv" }, "name\nann\nbob\n", DisplayName = "--delete-empty-rows")]
    [DataRow(new[] { "-x", "people.csv" }, "id,name,age\n1,ann,30\n2,,\n3,bob,\n", DisplayName = "-x keeps a row with any cell")]
    [DataRow(new[] { "-l", "-c", "2", "people.csv" }, "line_number,name\n1,ann\n2,\n3,bob\n", DisplayName = "-l numbers the rows")]
    [DataRow(new[] { "--linenumbers", "-c", "1", "dummy.csv" }, "line_number,a\n1,1\n", DisplayName = "--linenumbers")]
    [DataRow(new[] { "--zero", "-c", "0,2", "people.csv" }, "id,age\n1,30\n2,\n3,\n", DisplayName = "--zero numbers columns from 0")]
    [DataRow(new[] { "-H", "-c", "2", "dummy.csv" }, "b\nb\n2\n", DisplayName = "-H: default headers, the first row is data")]
    [DataRow(new[] { "--no-header-row", "-c", "c", "dummy.csv" }, "c\nc\n3\n", DisplayName = "--no-header-row selects a default header by name")]
    [DataRow(new[] { "-n", "people.csv" }, "  1: id\n  2: name\n  3: age\n", DisplayName = "-n lists the names")]
    [DataRow(new[] { "--names", "--zero", "people.csv" }, "  0: id\n  1: name\n  2: age\n", DisplayName = "--names with --zero")]
    [DataRow(new[] { "--add-bom", "dummy.csv" }, "\uFEFFa,b,c\n1,2,3\n", DisplayName = "--add-bom")]
    [DataRow(new[] { "-e", "latin-1", "-c", "1", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "-e decodes the input")]
    [DataRow(new[] { "--encoding", "latin-1", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "--encoding")]
    public void CutsTheFileAsCsvcutDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvcutRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-d", ";", "-c", "b" }, "a;b\n1;2\n", "b\n2\n", DisplayName = "-d reads another delimiter, writes commas")]
    [DataRow(new[] { "--delimiter", "|" }, "a|b\n1|2\n", "a,b\n1,2\n", DisplayName = "--delimiter")]
    [DataRow(new[] { "-t", "-c", "a" }, "a\tb\n1\t2\n", "a\n1\n", DisplayName = "-t reads tabs")]
    [DataRow(new[] { "--tabs" }, "a\tb\n1\t2\n", "a,b\n1,2\n", DisplayName = "--tabs")]
    [DataRow(new[] { "-q", "'", "-c", "a" }, "a,b\n'x,y',2\n", "a\n\"x,y\"\n", DisplayName = "-q reads another quote character")]
    [DataRow(new[] { "--quotechar", "'" }, "a,b\n'1',2\n", "a,b\n1,2\n", DisplayName = "--quotechar")]
    [DataRow(new[] { "-u", "2", "-x" }, "\"a\",\"b\"\n0,\"\"\n1,\"x\"\n", "a,b\n1.0,x\n", DisplayName = "-u 2 reads unquoted numbers as floats; -x counts 0.0 as empty")]
    [DataRow(new[] { "--quoting", "3", "-c", "a" }, "a,b\n\"x,2\n", "a\n\"\"\"x\"\n", DisplayName = "--quoting 3 keeps quotes as text")]
    [DataRow(new[] { "-b", "-p", "\\", "-c", "a" }, "a,b\n\"x\\\"y\",2\n", "a\n\"x\"\"y\"\n", DisplayName = "-b and -p read an escaped quote")]
    [DataRow(new[] { "--no-doublequote", "--escapechar", "\\" }, "a\n\"1\\\"\"\n", "a\n\"1\"\"\"\n", DisplayName = "--no-doublequote and --escapechar")]
    [DataRow(new[] { "-S", "-c", "b" }, "a, b\n1, 2\n", "b\n2\n", DisplayName = "-S skips the space after a delimiter")]
    [DataRow(new[] { "--skipinitialspace" }, "a, b\n1, 2\n", "a,b\n1,2\n", DisplayName = "--skipinitialspace")]
    [DataRow(new[] { "-K", "1", "-c", "b" }, "a comment\na,b\n1,2\n", "b\n2\n", DisplayName = "-K skips lines before the header")]
    [DataRow(new[] { "--skip-lines", "2", "-n" }, "x\ny\na,b\n", "  1: a\n  2: b\n", DisplayName = "--skip-lines with -n")]
    [DataRow(new[] { "-z", "5" }, "a,b\n1,2\n", "a,b\n1,2\n", DisplayName = "-z within the limit")]
    [DataRow(new[] { "-c", "1" }, "a,b\n1,2,3\n", "a\n1\n", DisplayName = "A long row is truncated")]
    [DataRow(new[] { "-" }, "a,b\n1,2\n", "a,b\n1,2\n", DisplayName = "FILE - reads standard input")]
    [DataRow(new string[0], "", "\n", DisplayName = "Empty input writes an empty header row")]
    public void ReadsStandardInputWithTheReaderOptions(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = CsvcutRunner.Run(arguments, input);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-c", "nope", "dummy.csv" }, "ColumnIdentifierError: Column 'nope' is invalid. It is neither an integer nor a column name. Column names are: 'a', 'b', 'c'\n", DisplayName = "Unknown column name")]
    [DataRow(new[] { "-c", "9", "dummy.csv" }, "ColumnIdentifierError: Column 9 is invalid. The last column is 'c' at index 3.\n", DisplayName = "Column number past the last")]
    [DataRow(new[] { "-v", "-c", "nope", "dummy.csv" }, "csvkit.exceptions.ColumnIdentifierError: Column 'nope' is invalid. It is neither an integer nor a column name. Column names are: 'a', 'b', 'c'\n", DisplayName = "-v names the qualified type")]
    [DataRow(new[] { "-n", "-H", "dummy.csv" }, "RequiredHeaderError: You cannot use --no-header-row with the -n or --names options.\n", DisplayName = "-n with -H (cli.py print_column_names)")]
    [DataRow(new[] { "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "Missing file")]
    [DataRow(new[] { "latin1.csv" }, "Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", DisplayName = "Undecodable input")]
    public void AnExceptionWritesCsvkitsMessageAndExitsOne(string[] arguments, string expectedError)
    {
        (int exitCode, _, string error) = CsvcutRunner.Run(arguments);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void MaxFieldSizeRejectsALongerFieldAndExitsOne()
    {
        (int exitCode, _, string error) = CsvcutRunner.Run(["--maxfieldsize", "3"], "a\nabcd\n");

        StringAssert.EndsWith(error, ": CSV contains a field longer than the maximum length of 3 characters on line 2. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n");
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--nope" }, "csvcut: error: unrecognized arguments: --nope\n", DisplayName = "Unknown option")]
    [DataRow(new[] { "-u", "6" }, "csvcut: error: argument -u/--quoting: invalid choice: '6' (choose from '0', '1', '2', '3', '4', '5')\n", DisplayName = "Bad -u choice")]
    [DataRow(new[] { "-K", "x" }, "csvcut: error: argument -K/--skip-lines: invalid int value: 'x'\n", DisplayName = "Bad -K integer")]
    [DataRow(new[] { "-c" }, "csvcut: error: argument -c/--columns: expected one argument\n", DisplayName = "-c without a value")]
    [DataRow(new[] { "-L", "en_US" }, "csvcut: error: unrecognized arguments: -L\n", DisplayName = "-L is overridden")]
    [DataRow(new[] { "--blanks" }, "csvcut: error: unrecognized arguments: --blanks\n", DisplayName = "--blanks is overridden")]
    public void AnArgumentErrorWritesTheUsageAndExitsTwo(string[] arguments, string expectedLastLine)
    {
        (int exitCode, string output, string error) = CsvcutRunner.Run(arguments);

        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "usage: csvcut ");
        StringAssert.EndsWith(error, expectedLastLine);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void VersionPrintsCsvcutsVersionAndExitsZero()
    {
        (int exitCode, string output, string error) = CsvcutRunner.Run(["-V"]);

        Assert.AreEqual("csvcut 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void HelpPrintsTheUsageAndDescriptionAndExitsZero()
    {
        (int exitCode, string output, _) = CsvcutRunner.Run(["--help"]);

        StringAssert.StartsWith(output, "usage: csvcut ");
        StringAssert.Contains(output, "\n\nFilter and truncate CSV files. Like the Unix \"cut\" command, but for tabular\ndata.\n");
        StringAssert.Contains(output, "-x, --delete-empty-rows");
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void AnInteractiveStandardInputGetsTheWaitingMessage()
    {
        (int exitCode, string output, string error) = CsvcutRunner.Run([], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
        Assert.AreEqual("a\n1\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void ZeroBytesAreDroppedFromAFileAsCsvkitDrops()
    {
        // LazyFile.__next__ (cli.py line 64); measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvcutRunner.Run(["-c", "1,2", "zero-bytes.csv"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b\nxy,2\n,z\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void ZeroBytesFromStandardInputAreKeptAsCsvkitKeeps()
    {
        // cli.py line 277 reads sys.stdin without LazyFile; measured with csvkit 2.2.0.
        (int exitCode, string output, string error) = CsvcutRunner.Run(["-c", "1,2"], CsvcutRunner.ZeroBytesCsv);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(CsvcutRunner.ZeroBytesCsv, output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void TheProcessOverloadRunsInTheProcessSurroundings()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvcutTool.Run(["--version"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("csvcut 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(null, false)]
    [DataRow("", false)]
    [DataRow("x", true)]
    [DataRow(0.0, false)]
    [DataRow(-0.0, false)]
    [DataRow(1.5, true)]
    [DataRow(double.NaN, true)]
    public void IsTrueFollowsPythonsTruthOfACell(object? cell, bool expected) =>
        Assert.AreEqual(expected, CsvcutTool.IsTrue(cell));

    [TestMethod]
    public void NullArgumentsAreRejected()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvcutTool.Run([], null!, TextWriter.Null, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvcutTool.Run([], TextReader.Null, null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvcutTool.Run([], TextReader.Null, TextWriter.Null, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvcutTool.Run([], TextReader.Null, TextWriter.Null, TextWriter.Null, null!));
    }
}
