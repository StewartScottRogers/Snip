namespace Snip.Csvkit.Csvpy.UnitTests;

/// <summary>
/// csvpy's options and failures, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvpy.py</c> and <c>csvkit/cli.py</c>,
/// agate 1.14.2's <c>csv_py3.py</c> and <c>Table.from_csv</c>, and CPython 3.14's <c>csv.DictReader</c> and
/// <c>getargs.c</c>, since no csvkit binary runs in a lane. Where csvkit would start the Python shell, snip writes
/// the no-shell message and exits 1 (ADR-0153).
/// </summary>
[TestClass]
public sealed class CsvpyToolTests
{
    private const string NoShell = "csvpy: Snip does not embed a Python interpreter, so there is no shell to start.\n";

    [TestMethod]
    [DataRow(new[] { "people.csv" }, DisplayName = "The default loads an agate.csv.reader (csvpy.py lines 62-67)")]
    [DataRow(new[] { "--dict", "people.csv" }, DisplayName = "--dict loads a DictReader (csvpy.py lines 44-49)")]
    [DataRow(new[] { "--agate", "people.csv" }, DisplayName = "--agate loads an agate.Table (csvpy.py lines 50-61)")]
    [DataRow(new[] { "--dict", "--agate", "people.csv" }, DisplayName = "--dict wins over --agate (the if comes first)")]
    [DataRow(new[] { "--no-number-ellipsis", "people.csv" }, DisplayName = "--no-number-ellipsis only sets an agate option (csvpy.py lines 38-39)")]
    [DataRow(new[] { "--agate", "--no-number-ellipsis", "people.csv" }, DisplayName = "--no-number-ellipsis with --agate")]
    [DataRow(new[] { "--agate", "-y", "0", "semicolon.csv" }, DisplayName = "-y 0 does not sniff")]
    [DataRow(new[] { "--agate", "--snifflimit", "-1", "semicolon.csv" }, DisplayName = "--snifflimit -1 sniffs the whole file (csvpy.py line 56)")]
    [DataRow(new[] { "--agate", "-I", "people.csv" }, DisplayName = "-I loads every column as Text")]
    [DataRow(new[] { "--agate", "--no-inference", "people.csv" }, DisplayName = "--no-inference")]
    [DataRow(new[] { "--agate", "-K", "1", "skip.csv" }, DisplayName = "-K with --agate is from_csv's skip_lines")]
    [DataRow(new[] { "--skip-lines", "1", "skip.csv" }, DisplayName = "--skip-lines reads the skipped lines (cli.py skip_lines)")]
    [DataRow(new[] { "--dict", "-K", "9", "skip.csv" }, DisplayName = "-K past the end with --dict")]
    [DataRow(new[] { "--agate", "-d", ";", "semicolon.csv" }, DisplayName = "-d")]
    [DataRow(new[] { "--delimiter", "|", "people.csv" }, DisplayName = "--delimiter")]
    [DataRow(new[] { "--agate", "-t", "people.csv" }, DisplayName = "-t")]
    [DataRow(new[] { "--dict", "--tabs", "people.csv" }, DisplayName = "--tabs")]
    [DataRow(new[] { "--agate", "-q", "'", "--quotechar", "'", "people.csv" }, DisplayName = "-q and --quotechar")]
    [DataRow(new[] { "--agate", "-u", "0", "people.csv" }, DisplayName = "-u")]
    [DataRow(new[] { "--quoting", "3", "people.csv" }, DisplayName = "--quoting")]
    [DataRow(new[] { "--agate", "-b", "-p", "\\", "people.csv" }, DisplayName = "-b and -p")]
    [DataRow(new[] { "--dict", "--no-doublequote", "--escapechar", "\\", "people.csv" }, DisplayName = "--no-doublequote and --escapechar")]
    [DataRow(new[] { "--agate", "-z", "100", "people.csv" }, DisplayName = "-z")]
    [DataRow(new[] { "--maxfieldsize", "100", "people.csv" }, DisplayName = "--maxfieldsize")]
    [DataRow(new[] { "--agate", "-e", "latin-1", "latin1.csv" }, DisplayName = "-e decodes the file")]
    [DataRow(new[] { "--encoding", "latin-1", "latin1.csv" }, DisplayName = "--encoding")]
    [DataRow(new[] { "--agate", "-L", "en_US", "people.csv" }, DisplayName = "-L")]
    [DataRow(new[] { "--locale", "en_US", "people.csv" }, DisplayName = "--locale")]
    [DataRow(new[] { "--agate", "-S", "people.csv" }, DisplayName = "-S")]
    [DataRow(new[] { "--skipinitialspace", "people.csv" }, DisplayName = "--skipinitialspace")]
    [DataRow(new[] { "--agate", "people.csv", "--blanks", "--null-value", "30" }, DisplayName = "--blanks and --null-value (nargs=+, so FILE goes first)")]
    [DataRow(new[] { "--agate", "--date-format", "%Y-%m-%d", "--datetime-format", "%Y", "--no-leading-zeroes", "people.csv" }, DisplayName = "--date-format, --datetime-format and --no-leading-zeroes")]
    [DataRow(new[] { "--agate", "-H", "people.csv" }, DisplayName = "-H with --agate hides agate's column-names warning (cli.py lines 142-144)")]
    [DataRow(new[] { "--no-header-row", "people.csv" }, DisplayName = "--no-header-row with the default reader (agate Reader takes header)")]
    [DataRow(new[] { "-v", "people.csv" }, DisplayName = "-v")]
    [DataRow(new[] { "--verbose", "--agate", "people.csv" }, DisplayName = "--verbose")]
    [DataRow(new[] { "ragged.csv" }, DisplayName = "The default reader reads no row, so a malformed file loads")]
    [DataRow(new[] { "--dict", "ragged.csv" }, DisplayName = "DictReader reads no row either")]
    [DataRow(new[] { "-e", "ascii", "latin1.csv" }, DisplayName = "Without -K nothing is decoded, so a wrong encoding loads")]
    [DataRow(new[] { "data.bz2" }, DisplayName = "Without -K a compressed file is opened, not read")]
    public void Run_FileLoads_WritesTheNoShellMessageAndExits1(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(arguments);

        Assert.AreEqual(NoShell, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_AgateTableNeedsSniffingWarnings_WarnsBeforeTheNoShellMessage()
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(["--agate", "one-column.csv"]);

        Assert.AreEqual("agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n" + NoShell, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-V" }, DisplayName = "-V")]
    [DataRow(new[] { "--version" }, DisplayName = "--version")]
    public void Run_Version_PrintsCsvpy220(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(arguments);

        Assert.AreEqual("csvpy 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_DescribesCsvpysOwnOptions()
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(["--help"]);

        StringAssert.StartsWith(output, "usage: csvpy [-h]");
        StringAssert.Contains(output, "Load a CSV file into a CSV reader and then drop into a Python shell.");
        StringAssert.Contains(output, "--dict ");
        StringAssert.Contains(output, "Load the CSV file into a DictReader.");
        StringAssert.Contains(output, "--agate ");
        StringAssert.Contains(output, "--no-number-ellipsis");
        StringAssert.Contains(output, "-y, --snifflimit SNIFF_LIMIT");
        StringAssert.Contains(output, "-I, --no-inference");
        Assert.DoesNotContain("--linenumbers", output);
        Assert.DoesNotContain("--zero", output);
        Assert.DoesNotContain("--add-bom", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-l", DisplayName = "-l (override_flags 'l', csvpy.py line 13)")]
    [DataRow("--linenumbers", DisplayName = "--linenumbers")]
    [DataRow("--zero", DisplayName = "--zero (override_flags 'zero')")]
    [DataRow("--add-bom", DisplayName = "--add-bom (override_flags 'add-bom')")]
    public void Run_RemovedOption_IsUnrecognizedWithExitCode2(string option)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run([option, "people.csv"]);

        StringAssert.StartsWith(error, "usage: csvpy [-h]");
        StringAssert.EndsWith(error, $"\ncsvpy: error: unrecognized arguments: {option}\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-y", "x", "people.csv" }, "csvpy: error: argument -y/--snifflimit: invalid int value: 'x'\n", DisplayName = "-y takes an int")]
    [DataRow(new[] { "--bogus", "people.csv" }, "csvpy: error: unrecognized arguments: --bogus\n", DisplayName = "An unknown option")]
    public void Run_BadArgument_ErrorsWithExitCode2(string[] arguments, string lastLine)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(arguments);

        StringAssert.EndsWith(error, lastLine);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], false, DisplayName = "No FILE is standard input (cli.py lines 273-277)")]
    [DataRow(new[] { "-" }, false, DisplayName = "- is standard input")]
    [DataRow(new[] { "" }, false, DisplayName = "An empty FILE is standard input (not path)")]
    [DataRow(new[] { "--dict" }, true, DisplayName = "A terminal on standard input is refused the same")]
    [DataRow(new[] { "--agate", "-" }, false, DisplayName = "--agate on standard input")]
    public void Run_StandardInput_ErrorsWithExitCode2(string[] arguments, bool standardInputIsTerminal)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(arguments, "a,b\n1,2\n", standardInputIsTerminal);

        StringAssert.StartsWith(error, "usage: csvpy [-h]");
        StringAssert.EndsWith(error, "\ncsvpy: error: csvpy cannot accept input as piped data via STDIN.\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputWithAnUnknownEncoding_RaisesLookupErrorFirst()
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(["-e", "bogus"]);

        Assert.AreEqual("LookupError: unknown encoding: bogus\n", error, "sys.stdin.reconfigure(encoding=...) runs before main (cli.py lines 135-136 and 276)");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file: self.input_file.name opens the LazyFile (csvpy.py lines 41-42)")]
    [DataRow(new[] { "--dict", "-H", "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file fails before --dict's reader")]
    [DataRow(new[] { "--agate", "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file with --agate")]
    [DataRow(new[] { "locked.csv" }, "PermissionError: [Errno 13] Permission denied: 'locked.csv'\n", DisplayName = "A file that refuses access")]
    [DataRow(new[] { "-e", "bogus", "people.csv" }, "LookupError: unknown encoding: bogus\n", DisplayName = "An unknown encoding: open's TextIOWrapper looks it up")]
    [DataRow(new[] { "-K", "1", "-e", "ascii", "latin1.csv" }, "Your file is not \"ascii\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", DisplayName = "-K reads lines, so a wrong encoding fails (cli.py lines 342-346)")]
    [DataRow(new[] { "--dict", "-K", "1", "data.bz2" }, "EOFError: Compressed file ended before the end-of-stream marker was reached\n", DisplayName = "-K reads a compressed file, here a truncated one")]
    [DataRow(new[] { "--dict", "-H", "people.csv" }, "TypeError: this function got an unexpected keyword argument 'header'\n", DisplayName = "--dict with -H: csv.reader refuses header (csv.py line 152, getargs.c lines 1534-1539)")]
    [DataRow(new[] { "--dict", "-d", "ab", "people.csv" }, "TypeError: \"delimiter\" must be a unicode character, not a string of length 2\n", DisplayName = "--dict validates the dialect (_csv.c lines 303-307)")]
    [DataRow(new[] { "-q", "ab", "people.csv" }, "TypeError: \"quotechar\" must be a unicode character or None, not a string of length 2\n", DisplayName = "The default reader validates the dialect (agate csv_py3.py line 24)")]
    [DataRow(new[] { "--agate", "-y", "0", "ragged.csv" }, "ValueError: Row 0 has 3 values, but Table only has 2 columns.\n", DisplayName = "--agate reads every row: a long row fails as csvsort's reader does (agate table/__init__.py lines 126-129)")]
    [DataRow(new[] { "--agate", "-z", "3", "people.csv" }, "FieldSizeLimitError: CSV contains a field longer than the maximum length of 3 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n", DisplayName = "--agate with -z below a field's length")]
    [DataRow(new[] { "--agate", "-L", "en_XX", "people.csv" }, "UnknownLocaleError: unknown locale 'en_XX'\n", DisplayName = "--agate with a locale Babel has no data for")]
    [DataRow(new[] { "-v", "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "-v prints the traceback's last line")]
    public void Run_Exception_ReportsItWithExitCode1(string[] arguments, string expectedError)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run(arguments);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("q*.csv", 123, "OSError: [Errno 22] Invalid argument: 'q*.csv'\n", DisplayName = "ERROR_INVALID_NAME, a wildcard that matched nothing")]
    [DataRow("a\u0001\nb", 123, "OSError: [Errno 22] Invalid argument: 'a\\x01\\nb'\n", DisplayName = "ERROR_INVALID_NAME, control characters")]
    [DataRow("busy.csv", 32, "PermissionError: [Errno 13] Permission denied: 'busy.csv'\n", DisplayName = "ERROR_SHARING_VIOLATION")]
    public void Run_FileTheSystemCannotOpen_RaisesPythonsOSError(string name, int windowsError, string expectedError)
    {
        (int exitCode, string output, string error) = CsvpyRunner.Run([name], _ => throw new IOException("The system's text", unchecked((int)0x80070000) | windowsError));

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_NameHoldingNul_RaisesValueErrorBeforeTheCodecIsLookedUp()
    {
        (int exitCode, _, string error) = CsvpyRunner.Run(["-e", "bogus", "a\0b"], File.OpenRead);

        Assert.AreEqual(OperatingSystem.IsWindows() ? "ValueError: embedded null character\n" : "ValueError: embedded null byte\n", error);
        Assert.AreEqual(1, exitCode);
    }

    /// <summary>.NET refuses a blank name on Windows with <see cref="ArgumentException"/>; <c>_wopen</c> gives it errno 2.</summary>
    [TestMethod]
    public void Run_BlankName_RaisesFileNotFoundError()
    {
        (int exitCode, _, string error) = CsvpyRunner.Run([" "], _ => throw new ArgumentException("The path is empty."));

        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: ' '\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_VeryLongName_RaisesThePlatformsError()
    {
        string name = new('a', 40000);
        string reason = OperatingSystem.IsWindows() ? "FileNotFoundError: [Errno 2] No such file or directory" : $"OSError: [Errno {(OperatingSystem.IsMacOS() ? 63 : 36)}] File name too long";

        (int exitCode, _, string error) = CsvpyRunner.Run([name], File.OpenRead);

        Assert.AreEqual($"{reason}: '{name}'\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_DirectoryOnWindows_RaisesPermissionError() => AssertDirectoryRaises("PermissionError: [Errno 13] Permission denied");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Run_DirectoryOffWindows_RaisesIsADirectoryError() => AssertDirectoryRaises("IsADirectoryError: [Errno 21] Is a directory");

    private static void AssertDirectoryRaises(string expected)
    {
        string directory = Directory.CreateTempSubdirectory("snip-csvpy-").FullName;
        try
        {
            (int exitCode, _, string error) = CsvpyRunner.Run([directory], File.OpenRead);

            Assert.AreEqual($"{expected}: '{directory.Replace("\\", "\\\\", StringComparison.Ordinal)}'\n", error);
            Assert.AreEqual(1, exitCode);
        }
        finally
        {
            Directory.Delete(directory);
        }
    }

    [TestMethod]
    public void Run_DirectoryNotFound_RaisesFileNotFoundError()
    {
        (int exitCode, _, string error) = CsvpyRunner.Run(["no/such/dir.csv"], _ => throw new DirectoryNotFoundException());

        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'no/such/dir.csv'\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void AsPythonException_OtherException_IsUnchanged()
    {
        InvalidOperationException error = new("x");

        Exception named = CsvpyTool.AsPythonException(error);

        Assert.AreSame(error, named);
    }

    [TestMethod]
    public void Run_NullStream_Throws()
    {
        Snip.Csvkit.Arguments.Input.CsvkitToolEnvironment environment = new(_ => null, false, false, 0, File.OpenRead);

        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyTool.Run([], null!, TextWriter.Null, TextWriter.Null, environment));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyTool.Run([], TextReader.Null, null!, TextWriter.Null, environment));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyTool.Run([], TextReader.Null, TextWriter.Null, null!, environment));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvpyTool.Run([], TextReader.Null, TextWriter.Null, TextWriter.Null, null!));
    }

    [TestMethod]
    public void Run_ProcessSurroundings_RunsWithoutAnEnvironment()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvpyTool.Run(["-V"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("csvpy 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }
}
