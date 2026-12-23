namespace Snip.Csvkit.Csvstack.UnitTests;

/// <summary>
/// csvstack's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvstack.py</c> and <c>csvkit/cli.py</c>,
/// agate 1.14.2's <c>agate/csv_py3.py</c> and CPython 3.14's <c>Lib/csv.py</c>, since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class CsvstackToolTests
{
    private const string ClosedFile = "ValueError: I/O operation on closed file.\n";

    [TestMethod]
    [DataRow(new[] { "a.csv", "b.csv" }, "a,b,c\n1,2,\n,3,4\n", DisplayName = "Headers are the union in first-seen order (lines 77-81)")]
    [DataRow(new[] { "-g", "x,y", "a.csv", "b.csv" }, "group,a,b,c\nx,1,2,\ny,,3,4\n", DisplayName = "-g adds a group column named group (lines 58, 101-102)")]
    [DataRow(new[] { "--groups", "x,y", "-n", "year", "a.csv", "b.csv" }, "year,a,b,c\nx,1,2,\ny,,3,4\n", DisplayName = "--groups with -n names the column")]
    [DataRow(new[] { "-g", "x", "--group-name", "", "a.csv" }, "group,a,b\nx,1,2\n", DisplayName = "An empty --group-name falls back to group")]
    [DataRow(new[] { "--group-name", "year", "a.csv" }, "a,b\n1,2\n", DisplayName = "-n without -g adds nothing")]
    [DataRow(new[] { "-g", "", "a.csv" }, "group,a,b\n,1,2\n", DisplayName = "An empty -g is one empty group")]
    [DataRow(new[] { "--filenames", "a.csv", "dir/c.csv" }, "group,a,b\na.csv,1,2\nc.csv,5,6\n", DisplayName = "--filenames groups by each file's basename (line 119)")]
    [DataRow(new[] { "--filenames", "-g", "x", "a.csv", "b.csv" }, "group,a,b,c\na.csv,1,2,\nb.csv,,3,4\n", DisplayName = "--filenames ignores -g and its count")]
    [DataRow(new[] { "-n", "a", "-g", "x", "a.csv" }, "a,a,b\nx,x,2\n", DisplayName = "A group name equal to a header fills both columns")]
    [DataRow(new[] { "-H", "a.csv", "b.csv" }, "a,b\na,b\n1,2\nb,c\n3,4\n", DisplayName = "-H: the first file's width gives default headers (lines 89-99)")]
    [DataRow(new[] { "--no-header-row", "-g", "x,y", "a.csv", "b.csv" }, "group,a,b\nx,a,b\nx,1,2\ny,b,c\ny,3,4\n", DisplayName = "--no-header-row with -g puts the group first (line 141)")]
    [DataRow(new[] { "-H", "--filenames", "dir/c.csv" }, "group,a,b\nc.csv,a,b\nc.csv,5,6\n", DisplayName = "-H with --filenames")]
    [DataRow(new[] { "--filenames", "a\rb.csv", "a\u0001b.csv" }, "group,a,b\n\"a\nb.csv\",1,2\na\u0001b.csv,1,2\n", DisplayName = "--filenames writes a \\r in a name as \\n, quoted, and other control characters as they are")]
    [DataRow(new[] { "-H", "--filenames", "a\rb.csv" }, "group,a,b\n\"a\nb.csv\",a,b\n\"a\nb.csv\",1,2\n", DisplayName = "-H with --filenames and a \\r in the name")]
    [DataRow(new[] { "-l", "a.csv", "b.csv" }, "line_number,a,b,c\n1,1,2,\n2,,3,4\n", DisplayName = "-l numbers the rows (agate DictWriter)")]
    [DataRow(new[] { "--linenumbers", "-H", "a.csv" }, "line_number,a,b\n1,a,b\n2,1,2\n", DisplayName = "--linenumbers with -H (agate Writer)")]
    [DataRow(new[] { "-K", "1", "skip.csv", "a.csv" }, "x,y,1,2\n7,8,,\n", DisplayName = "-K skips lines in each file, in both passes")]
    [DataRow(new[] { "-K", "5", "a.csv" }, "\n", DisplayName = "-K past the end of a file leaves no header")]
    [DataRow(new[] { "--skip-lines", "1", "-H", "skip.csv" }, "a,b\nx,y\n7,8\n", DisplayName = "--skip-lines with -H")]
    [DataRow(new[] { "-d", ";", "semicolon.csv" }, "a,b\n1,2\n", DisplayName = "-d reads another delimiter, writes commas")]
    [DataRow(new[] { "--delimiter", ";", "-H", "semicolon.csv" }, "a,b\na,b\n1,2\n", DisplayName = "--delimiter with -H")]
    [DataRow(new[] { "-e", "latin-1", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "-e decodes the files")]
    [DataRow(new[] { "--encoding", "latin-1", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "--encoding")]
    [DataRow(new[] { "--add-bom", "a.csv" }, "\uFEFFa,b\n1,2\n", DisplayName = "--add-bom")]
    [DataRow(new[] { "--zero", "a.csv" }, "a,b\n1,2\n", DisplayName = "--zero changes nothing csvstack writes")]
    [DataRow(new[] { "-z", "5", "a.csv" }, "a,b\n1,2\n", DisplayName = "-z within the limit")]
    [DataRow(new[] { "--maxfieldsize", "5", "-H", "a.csv" }, "a,b\na,b\n1,2\n", DisplayName = "--maxfieldsize with -H")]
    public void Run_Files_StacksAsCsvstackDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_FilenamesWithWindowsPathsOnWindows_GroupsByNtpathBasename()
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(["--filenames", @"dir\d.csv", "C:e.csv"]);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("group,a,b\nd.csv,5,6\ne.csv,7,8\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_FilenamesWithWindowsPathsElsewhere_GroupsByTheWholeName()
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(["--filenames", @"dir\d.csv", "C:e.csv"]);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("group,a,b\ndir\\d.csv,5,6\nC:e.csv,7,8\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], "a\n1\n", "a\n1\n", DisplayName = "No FILE reads standard input (default ['-'])")]
    [DataRow(new[] { "-", "a.csv" }, "a,x\n9,8\n", "a,x,b\n9,8,\n1,,2\n", DisplayName = "Standard input's header is kept from the first pass (lines 84-85, 127-128)")]
    [DataRow(new[] { "--filenames", "-" }, "a\n1\n", "group,a\n<stdin>,1\n", DisplayName = "--filenames names standard input <stdin>")]
    [DataRow(new[] { "-H", "-g", "g" }, "1,2\n3,4\n", "group,a,b\n1,2\ng,3,4\n", DisplayName = "-H on standard input writes its first row back without the group (lines 133-134)")]
    [DataRow(new[] { "-K", "1" }, "skip\na\n1\n", "a\n1\n", DisplayName = "-K skips standard input once (line 122)")]
    [DataRow(new[] { "-H", "-K", "1", "skip.csv", "-" }, "#s\n5,6\n", "a,b\nx,y\n7,8\n#s\n5,6\n", DisplayName = "-H: standard input after the first file is not skipped")]
    [DataRow(new[] { "-" }, "a\n\"x\ry\"\n", "a\n\"x\ny\"\n", DisplayName = "A \\r in a value is written as \\n (agate DictWriter)")]
    [DataRow(new[] { "-" }, "a,b\n1\n", "a,b\n1,\n", DisplayName = "A short row's missing values are empty")]
    [DataRow(new[] { "-" }, "a\n\n1\n", "a\n1\n", DisplayName = "Blank rows are dropped with headers (csv.DictReader)")]
    [DataRow(new[] { "-H" }, "1\n\n2\n", "a\n1\n\n2\n", DisplayName = "Blank rows are kept with -H")]
    [DataRow(new[] { "-" }, "", "\n", DisplayName = "Empty input writes an empty header row")]
    [DataRow(new[] { "-H" }, "", "\n", DisplayName = "Empty input with -H writes an empty header row")]
    [DataRow(new[] { "-t" }, "a\tb\n1\t2\n", "a,b\n1,2\n", DisplayName = "-t reads tabs")]
    [DataRow(new[] { "--tabs" }, "a\tb\n1\t2\n", "a,b\n1,2\n", DisplayName = "--tabs")]
    [DataRow(new[] { "-q", "'" }, "a\n'x,y'\n", "a\n\"x,y\"\n", DisplayName = "-q reads another quote character")]
    [DataRow(new[] { "--quotechar", "'" }, "a\n'1'\n", "a\n1\n", DisplayName = "--quotechar")]
    [DataRow(new[] { "-u", "2" }, "\"a\"\n1\n", "a\n1.0\n", DisplayName = "-u 2 reads unquoted numbers as floats")]
    [DataRow(new[] { "--quoting", "3" }, "a\n\"x\n", "a\n\"\"\"x\"\n", DisplayName = "--quoting 3 keeps quotes as text")]
    [DataRow(new[] { "-b", "-p", "\\" }, "a\n\"x\\\"y\"\n", "a\n\"x\"\"y\"\n", DisplayName = "-b and -p read an escaped quote")]
    [DataRow(new[] { "--no-doublequote", "--escapechar", "\\" }, "a\n\"1\\\"\"\n", "a\n\"1\"\"\"\n", DisplayName = "--no-doublequote and --escapechar")]
    [DataRow(new[] { "-S" }, "a, b\n1, 2\n", "a,b\n1,2\n", DisplayName = "-S skips the space after a delimiter")]
    [DataRow(new[] { "--skipinitialspace", "-H" }, "a, b\n", "a,b\na,b\n", DisplayName = "--skipinitialspace with -H")]
    public void Run_StandardInput_StacksAsCsvstackDoes(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(arguments, input);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "long.csv" }, "", "a\n", "ValueError: dict contains fields not in fieldnames: None\n", DisplayName = "A row longer than its header (csv.DictWriter extrasaction='raise')")]
    [DataRow(new[] { "blank.csv" }, "", "\n", "ValueError: dict contains fields not in fieldnames: None\n", DisplayName = "A blank header line gives no field names")]
    [DataRow(new[] { "-v", "long.csv" }, "", "a\n", "ValueError: dict contains fields not in fieldnames: None\n", DisplayName = "-v")]
    [DataRow(new[] { "-", "-" }, "a\n1\n", "", "UnsupportedOperation: It is not possible to set the encoding or newline of stream after the first read\n", DisplayName = "Standard input twice: the second reconfigure fails (cli.py line 276)")]
    [DataRow(new[] { "--verbose", "-", "-" }, "a\n1\n", "", "io.UnsupportedOperation: It is not possible to set the encoding or newline of stream after the first read\n", DisplayName = "--verbose names the qualified type")]
    [DataRow(new[] { "-", "-" }, "a", "a\n", ClosedFile, DisplayName = "Standard input twice: closed after its first stacking (line 145)")]
    [DataRow(new[] { "-H", "-", "-" }, "1\n2\n", "a\n1\n2\n", ClosedFile, DisplayName = "-H with standard input twice")]
    [DataRow(new[] { "" }, "a\n1\n", "a\n", ClosedFile, DisplayName = "An empty path is standard input, closed in the first pass (line 87)")]
    [DataRow(new[] { "-K", "1", "" }, "#\na\n1\n", "a\n", ClosedFile, DisplayName = "An empty path with -K reads the closed standard input")]
    [DataRow(new[] { "", "" }, "a", "", ClosedFile, DisplayName = "An empty path twice reconfigures a closed standard input")]
    [DataRow(new[] { "-H", "" }, "1\n", "a\n", ClosedFile, DisplayName = "-H with an empty path")]
    [DataRow(new[] { "missing.csv" }, "", "", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "Missing file")]
    [DataRow(new[] { "-H", "a.csv", "missing.csv" }, "", "a,b\na,b\n1,2\n", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "-H opens later files only in the second pass")]
    [DataRow(new[] { "latin1.csv" }, "", "", "Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", DisplayName = "Undecodable input")]
    [DataRow(new[] { "-z", "1", "-" }, "ab\n", "", "Error: field larger than field limit (1)\n", DisplayName = "-z with headers: csv.DictReader's _csv.Error")]
    public void Run_Exception_WritesCsvkitsMessageAndExitsOne(string[] arguments, string input, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(arguments, input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FieldOverTheLimitWithNoHeaderRow_WritesAgatesFieldSizeLimitMessage()
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(["-z", "1", "-H", "-"], "ab\n");

        // The handler's type name is BL-259's; csvkit writes FieldSizeLimitError before this message.
        Assert.EndsWith(": CSV contains a field longer than the maximum length of 1 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-g", "x", "a.csv", "b.csv" }, DisplayName = "Fewer groups than files")]
    [DataRow(new[] { "--groups", "x,y,z", "a.csv", "b.csv" }, DisplayName = "More groups than files")]
    [DataRow(new[] { "-g", "x,y" }, DisplayName = "Two groups for standard input alone")]
    public void Run_GroupCountMismatch_ArgparseErrorExitsTwo(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(arguments);

        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: csvstack ", error);
        Assert.EndsWith("\ncsvstack: error: The number of grouping values must be equal to the number of CSV files being stacked.\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndNoFile_WarnsThenReads()
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run([], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
        Assert.AreEqual("a\n1\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndGroupCountMismatch_WarnsBeforeTheError()
    {
        (int exitCode, _, string error) = CsvstackRunner.Run(["-", "-g", "x,y"], standardInputIsTerminal: true);

        Assert.StartsWith("No input file or piped data provided. Waiting for standard input:\nusage: csvstack ", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndAFile_DoesNotWarn()
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run(["a.csv"], standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("a,b\n1,2\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-V", DisplayName = "-V")]
    [DataRow("--version", DisplayName = "--version")]
    public void Run_Version_PrintsCsvstack220(string option)
    {
        (int exitCode, string output, string error) = CsvstackRunner.Run([option]);

        Assert.AreEqual("csvstack 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_PrintsUsageWithFileOperandsAndOwnOptions()
    {
        (int exitCode, string output, _) = CsvstackRunner.Run(["-h"]);

        Assert.StartsWith("usage: csvstack [-h]", output);
        Assert.Contains("[FILE ...]", output);
        Assert.Contains("Stack up the rows from multiple CSV files, optionally adding a grouping value.", output);
        Assert.Contains("--filenames", output);
        Assert.DoesNotContain("--blanks", output);
        Assert.DoesNotContain("--locale", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-L", DisplayName = "-L is overridden")]
    [DataRow("--blanks", DisplayName = "--blanks is overridden")]
    public void Run_OverriddenOption_ArgparseErrorExitsTwo(string option)
    {
        (int exitCode, _, string error) = CsvstackRunner.Run([option, "x", "a.csv"]);

        Assert.Contains($"csvstack: error: unrecognized arguments: {option}", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_NullStandardInput_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvstackTool.Run([], null!, TextWriter.Null, TextWriter.Null));
    }
}
