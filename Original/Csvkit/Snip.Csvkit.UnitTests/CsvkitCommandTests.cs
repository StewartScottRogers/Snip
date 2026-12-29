using System.Text;
using Snip.Command.Abstractions;
using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Sqlite.UnitTests.Writing;
using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit;

// csvkit has no release binary, so the oracle for these end-to-end tests is csvkit 2.2.0's own test suite
// and source (git tag 2.2.0 of github.com/wireservice/csvkit, MIT; ADR-0066), with agate 1.14.2 where csvkit
// hands the bytes to agate. Every expectation cites the line it comes from. csvkit's tests read their output
// back through get_output (tests/utils.py:51-60): assertLines (tests/utils.py:94-103) compares the bytes line
// by line, and assertRows (tests/utils.py:86-92) compares the parsed rows, whose bytes agate's writer ends with
// "\n" (agate 1.14.2 agate/csv_py3.py:110-111).
[TestClass]
public sealed class CsvkitCommandTests
{
    private const string UsageLine =
        "usage: snip csv {csvclean,csvcut,csvformat,csvgrep,csvjoin,csvjson,csvlook,csvpy,csvsort,csvsql,csvstack,csvstat,in2csv,sql2csv} [arguments ...]\n";

    // csvkit 2.2.0's examples/testjson.json, byte for byte (its lines end in a space after each comma).
    private const string TestJsonJson =
        "[\n" +
        "    {\n" +
        "        \"text\": \"Chicago Reader\", \n" +
        "        \"float\": 1.0, \n" +
        "        \"datetime\": \"1971-01-01T04:14:00\", \n" +
        "        \"boolean\": true, \n" +
        "        \"time\": \"04:14:00\", \n" +
        "        \"date\": \"1971-01-01\", \n" +
        "        \"integer\": 40\n" +
        "    }, \n" +
        "    {\n" +
        "        \"text\": \"Chicago Sun-Times\", \n" +
        "        \"float\": 1.27, \n" +
        "        \"datetime\": \"1948-01-01T14:57:13\", \n" +
        "        \"boolean\": true, \n" +
        "        \"time\": \"14:57:13\", \n" +
        "        \"date\": \"1948-01-01\", \n" +
        "        \"integer\": 63\n" +
        "    }, \n" +
        "    {\n" +
        "        \"text\": \"Chicago Tribune\", \n" +
        "        \"float\": 41800000.01, \n" +
        "        \"datetime\": \"1920-01-01T00:00:00\", \n" +
        "        \"boolean\": false, \n" +
        "        \"time\": \"00:00:00\", \n" +
        "        \"date\": \"1920-01-01\", \n" +
        "        \"integer\": 164\n" +
        "    }, \n" +
        "    {\n" +
        "        \"text\": \"This row has blanks\", \n" +
        "        \"float\": \"\", \n" +
        "        \"datetime\": \"\", \n" +
        "        \"boolean\": \"\", \n" +
        "        \"time\": \"\", \n" +
        "        \"date\": \"\", \n" +
        "        \"integer\": \"\"\n" +
        "    }, \n" +
        "    {\n" +
        "        \"text\": \"Unicode! Σ\", \n" +
        "        \"float\": \"\", \n" +
        "        \"datetime\": \"\", \n" +
        "        \"boolean\": \"\", \n" +
        "        \"time\": \"\", \n" +
        "        \"date\": \"\", \n" +
        "        \"integer\": \"\"\n" +
        "    }\n" +
        "]\n";

    // csvkit 2.2.0's examples/testjson_converted.csv, byte for byte.
    private const string TestJsonConvertedCsv =
        "text,float,datetime,boolean,time,date,integer\n" +
        "Chicago Reader,1.0,1971-01-01T04:14:00,True,4:14:00,1971-01-01,40\n" +
        "Chicago Sun-Times,1.27,1948-01-01T14:57:13,True,14:57:13,1948-01-01,63\n" +
        "Chicago Tribune,41800000.01,1920-01-01T00:00:00,False,0:00:00,1920-01-01,164\n" +
        "This row has blanks,,,,,,\n" +
        "Unicode! Σ,,,,,,\n";

    // Each fixture is the csvkit 2.2.0 examples/ file of that name, byte for byte.
    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["dummy.csv"] = "a,b,c\n1,2,3\n",
        ["dummy2.csv"] = "a,b,c\n1,2,3\n",
        ["dummy3.csv"] = "a,b,c\n1,2,3\n1,4,5\n",
        ["join_a_short.csv"] = "a,b,c\n1,b\n2\n3,b,c\n",
        ["join_b.csv"] = "a,b,c\n1,b,c\n1,b,c\n4,b,c\n",
        ["no_header_row.csv"] = "1,2,3\n",
        ["test_utf8.csv"] = "foo,bar,baz\n1,2,3\n4,5,ʤ",
        ["testjson.json"] = TestJsonJson,
    };

    // snip's own: the command's name and upstream (ADR-0067); csvkit has no counterpart.
    [TestMethod]
    public void Command_NamesItsSubcommandAndUpstream()
    {
        CsvkitCommand command = new();

        Assert.AreEqual("csv", command.Name);
        Assert.IsFalse(string.IsNullOrWhiteSpace(command.Summary));
        Assert.AreEqual("csvkit", command.Upstream.Name);
        Assert.AreEqual(new Uri("https://github.com/wireservice/csvkit"), command.Upstream.Repository);
        Assert.IsTrue(command.IsPorted);
    }

    // snip's own: --ai-help names every tool csvkit 2.2.0's setup.py:6-21 (bins) installs as console scripts (setup.py:58-62).
    [TestMethod]
    [DataRow("csvclean")]
    [DataRow("csvcut")]
    [DataRow("csvformat")]
    [DataRow("csvgrep")]
    [DataRow("csvjoin")]
    [DataRow("csvjson")]
    [DataRow("csvlook")]
    [DataRow("csvpy")]
    [DataRow("csvsort")]
    [DataRow("csvsql")]
    [DataRow("csvstack")]
    [DataRow("csvstat")]
    [DataRow("in2csv")]
    [DataRow("sql2csv")]
    public void AiHelp_EveryCsvkitTool_IsListed(string toolName)
    {
        string aiHelp = new CsvkitCommand().AiHelp;

        StringAssert.Contains(aiHelp, $"`{toolName}`");
    }

    // One case per ported tool, each a csvkit 2.2.0 test on its own examples/ fixture:
    // csvclean:  tests/test_utilities/test_csvclean.py:87-90 (test_no_header_row).
    // csvcut -c: tests/test_utilities/test_csvcut.py:21-25 (test_simple).
    // csvcut -n: tests/utils.py:113-119 (NamesTests.test_names, mixed into TestCSVCut at test_csvcut.py:8);
    //            the "%3i: %s\n" format is csvkit/cli.py:450-451.
    // csvformat: tests/test_utilities/test_csvformat.py:44-48 (test_delimiter).
    // csvgrep:   tests/test_utilities/test_csvgrep.py:31-35 (test_match).
    // csvjoin:   in Run_CsvjoinOnShortRows_WritesJoinShortAndAgatesSniffWarning below.
    // csvjson:  tests/test_utilities/test_csvjson.py:35-37 (test_simple) for the values; the bytes are one
    //            json.dump of a list with no trailing newline (csvkit/utilities/csvjson.py:124-130, agate
    //            1.14.2 agate/table/to_json.py:86-93), "1" infers as Boolean true (agate/data_types/boolean.py:7)
    //            and a Number serialises as a float (agate/data_types/number.py:111-115).
    // csvlook:   tests/test_utilities/test_csvlook.py:37-43 (test_simple).
    // csvsort:   tests/test_utilities/test_csvsort.py:16-21 (test_runs); the fixture has no final newline.
    // csvstack:  tests/test_utilities/test_csvstack.py:58-63 (test_multiple_file_stack).
    // csvstat:   csvkit/utilities/csvstat.py:174-180 (--count writes "%i\n" of the rows after the header),
    //            the format test_csvstat.py:57-59 (test_count_only) pins on a 212 KB fixture.
    // csvsql:    the CREATE TABLE of test_csvsql.py:78-86 (test_linenumbers), whose file is dummy.csv too, under the file's own name.
    // sql2csv:   test_csvsql.py's test_query_empty query, through sql2csv.py:84-91.
    // in2csv:    tests/test_utilities/test_in2csv.py:131-132 (test_convert_json) through assertConverted
    //            (test_in2csv.py:14-18), which compares the output with examples/testjson_converted.csv whole.
    [TestMethod]
    [DataRow(new[] { "csvclean", "--length-mismatch", "no_header_row.csv" }, "1,2,3\n")]
    [DataRow(new[] { "csvcut", "-c", "1,3", "dummy.csv" }, "a,c\n1,3\n")]
    [DataRow(new[] { "csvcut", "-n", "dummy.csv" }, "  1: a\n  2: b\n  3: c\n")]
    [DataRow(new[] { "csvformat", "-D", "|", "dummy.csv" }, "a|b|c\n1|2|3\n")]
    [DataRow(new[] { "csvgrep", "-c", "1", "-m", "1", "dummy.csv" }, "a,b,c\n1,2,3\n")]
    [DataRow(new[] { "csvjson", "dummy.csv" }, """[{"a": true, "b": 2.0, "c": 3.0}]""")]
    [DataRow(new[] { "csvlook", "dummy3.csv" }, "|    a | b | c |\n| ---- | - | - |\n| True | 2 | 3 |\n| True | 4 | 5 |\n")]
    [DataRow(new[] { "csvsort", "test_utf8.csv" }, "foo,bar,baz\n1,2,3\n4,5,ʤ\n")]
    [DataRow(new[] { "csvstack", "dummy.csv", "dummy2.csv" }, "a,b,c\n1,2,3\n1,2,3\n")]
    [DataRow(new[] { "csvstat", "--count", "dummy3.csv" }, "2\n")]
    [DataRow(new[] { "csvsql", "dummy.csv" }, "CREATE TABLE dummy (\n\ta BOOLEAN NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n")]
    [DataRow(new[] { "csvsql", "--query", "select c, b from dummy", "dummy.csv" }, "c,b\n3.0,2.0\n")]
    [DataRow(new[] { "sql2csv", "--query", "SELECT 1" }, "1\n1\n")]
    [DataRow(new[] { "in2csv", "-f", "json", "testjson.json" }, TestJsonConvertedCsv)]
    public void Run_PortedTool_WritesThatToolsOutput(string[] arguments, string expectedOutput)
    {
        (int exitCode, string output, string error) = Run(arguments);

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(string.Empty, error);
    }

    // stdout: tests/test_utilities/test_csvjoin.py:71-74 (test_left_short_columns), whose expected output is
    // examples/join_short.csv read whole. stderr: csvkit's tests ignore agate's warnings (tests/utils.py:49), but
    // join_a_short.csv's ragged rows defeat the sniffer, so agate 1.14.2 warns (agate/csv_py3.py:149-153, with
    // stacklevel=2 naming its caller agate/table/from_csv.py:83), in the package-relative form of ADR-0133.
    [TestMethod]
    public void Run_CsvjoinOnShortRows_WritesJoinShortAndAgatesSniffWarning()
    {
        (int exitCode, string output, string error) = Run(["csvjoin", "-c", "a", "join_a_short.csv", "join_b.csv"]);

        Assert.AreEqual(0, exitCode, error);
        Assert.AreEqual("a,b,c,b2,c2\n1,b,,b,c\n1,b,,b,c\n", output);
        Assert.AreEqual(
            "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n" +
            "  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n",
            error);
    }

    // tests/test_utilities/test_csvsort.py:90-98 (test_stdin): with no file, the tool reads standard input
    // (csvkit/cli.py:273-277).
    [TestMethod]
    public void Run_ToolWithoutFile_ReadsTheInvocationsStandardInput()
    {
        (int exitCode, string output, _) = Run(["csvsort"], "a,b,c\n4,5,6\n1,2,3\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,2,3\n4,5,6\n", output);
    }

    // Measured with csvkit 2.2.0 (cli.py line 276): -e decodes piped standard input, and bytes not in it end the run (ADR-0533).
    [TestMethod]
    [DataRow("latin-1", 0, "b\n\u00E9\n", "")]
    [DataRow("utf-8", 1, "", "Your file is not \"utf-8\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n")]
    public void Run_EncodingWithRedirectedStandardInput_DecodesItsBytes(string encoding, int expectedExitCode, string expectedOutput, string expectedError)
    {
        using StreamReader input = new(new MemoryStream([.. "a,b\n1,"u8, 0xE9, (byte)'\n']), new System.Text.UTF8Encoding(false), detectEncodingFromByteOrderMarks: false);
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = new CsvkitCommand().Run(new SnipInvocation(["csvcut", "-e", encoding, "-c", "b"], input, output, error, CancellationToken.None));

        Assert.AreEqual((expectedExitCode, expectedOutput, expectedError), (exitCode, output.ToString(), error.ToString()));
    }

    // tests/utils.py:71-84 (assertError): an argument error exits 2 and its last stderr line is
    // "<tool>: error: <message>"; "unrecognized arguments: --bogus" is the message argparse's parse_args gives.
    [TestMethod]
    public void Run_ToolsArgumentError_IsTheToolsOwnUsageErrorAndExitCode()
    {
        (int exitCode, string output, string error) = Run(["csvcut", "--bogus"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "usage: csvcut ");
        StringAssert.EndsWith(error, "csvcut: error: unrecognized arguments: --bogus\n");
    }

    // csvkit/cli.py:265-267 (-V's version is "%(prog)s 2.2.0"); tests/test_utilities/test_in2csv.py:24-28
    // (test_version) pins exit 0.
    [TestMethod]
    public void Run_ToolsVersion_NamesTheTool()
    {
        (int exitCode, string output, _) = Run(["csvstat", "-V"]);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("csvstat 2.2.0\n", output);
    }

    // snip's own: the tool operand is snip csv's (ADR-0067); csvkit installs each tool as its own command.
    [TestMethod]
    public void Run_NoTool_WritesTheUsageLineAndExits2()
    {
        (int exitCode, string output, string error) = Run([]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(UsageLine + "snip csv: error: the following arguments are required: tool\n", error);
    }

    // snip's own: the tool operand is snip csv's (ADR-0067); csvkit installs each tool as its own command.
    [TestMethod]
    public void Run_UnknownTool_WritesTheUsageLineAndExits2()
    {
        (int exitCode, string output, string error) = Run(["cut", "-c", "1"]);

        Assert.AreEqual(2, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(
            UsageLine + "snip csv: error: argument tool: invalid choice: 'cut' (choose from csvclean, csvcut, csvformat, csvgrep, csvjoin, csvjson, csvlook, csvpy, csvsort, csvsql, csvstack, csvstat, in2csv, sql2csv)\n",
            error);
    }

    // Snip has no Python shell to start (ADR-0153): csvpy loads the file and says so.
    [TestMethod]
    public void Run_Csvpy_LoadsTheFileAndSaysThereIsNoShell()
    {
        Assert.AreEqual((1, string.Empty, "csvpy: Snip does not embed a Python interpreter, so there is no shell to start.\n"), Run(["csvpy", "dummy.csv"]));
        StringAssert.StartsWith(Run(["csvpy", "missing.csv"]).Error, "FileNotFoundError: ");
    }

    // snip's own: every tool of csvkit 2.2.0's setup.py:6-21 answers as itself, none through NotYetPorted.Report.
    [TestMethod]
    public void Run_EveryToolsVersion_IsTheToolsOwn()
    {
        Assert.HasCount(14, CsvkitTools.Names);
        foreach (string toolName in CsvkitTools.Names)
        {
            Assert.AreEqual((0, $"{toolName} 2.2.0\n", string.Empty), Run([toolName, "-V"]));
        }
    }

    [TestMethod]
    public void Run_CsvsqlThenSql2csv_ShareTheCommandsDatabaseFiles()
    {
        MemorySqliteFileStore files = new();

        Assert.AreEqual((0, string.Empty, string.Empty), Run(["csvsql", "--db", "sqlite:///x.db", "--insert", "dummy.csv"], databaseFiles: files));
        Assert.AreEqual((0, "a,b,c\n1,2.0,3.0\n", string.Empty), Run(["sql2csv", "--db", "sqlite:///x.db", "--query", "select * from dummy"], databaseFiles: files));

        Assert.HasCount(1, files.Files);
    }

    // snip's own (ADR-0183): the command the MCP server serves, on the real disk.
    [TestMethod]
    public void WithReadOnlyDatabaseFiles_ReadsADatabaseFileAndNeverCreatesOrChangesOne()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("snip-csv-");
        try
        {
            string path = Path.Join(directory.FullName, "x.db");
            string csv = Path.Join(directory.FullName, "t.csv");
            File.WriteAllText(csv, "a,b\nx,z\n");
            CsvkitCommand readOnly = CsvkitCommand.WithReadOnlyDatabaseFiles();
            // These runs read the real environment: -e keeps a PYTHONIOENCODING of the test run's shell out (ADR-0527).
            string[] insert = ["csvsql", "-e", "utf-8", "--db", $"sqlite:///{path}", "--insert", csv];

            AssertRefused(RunCommand(readOnly, insert));
            Assert.IsFalse(File.Exists(path));

            Assert.AreEqual((0, string.Empty, string.Empty), RunCommand(new CsvkitCommand(), insert));
            byte[] before = File.ReadAllBytes(path);

            Assert.AreEqual((0, "a,b\nx,z\n", string.Empty), RunCommand(readOnly, ["sql2csv", "--db", $"sqlite:///{path}", "--query", "select * from t"]));
            AssertRefused(RunCommand(readOnly, [.. insert, "--no-create"]));
            AssertRefused(RunCommand(readOnly, [.. insert, "--overwrite", "--no-inference", "--no-constraints"]));
            AssertRefused(RunCommand(readOnly, ["sql2csv", "--db", $"sqlite:///{path}", "--query", "drop table t"]));
            CollectionAssert.AreEqual(before, File.ReadAllBytes(path));
            Assert.HasCount(2, directory.GetFiles());
            Assert.AreEqual((0, "b\nz\n", string.Empty), RunCommand(readOnly, ["csvsql", "-e", "utf-8", "--query", "select b from t", csv]));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [TestMethod]
    public void WithReadOnlyDatabaseFiles_SaysSoInItsSummary()
    {
        StringAssert.EndsWith(CsvkitCommand.WithReadOnlyDatabaseFiles().Summary, "csvsql and sql2csv never create or change a database file here");
    }

    // snip's own: what a caller must know before it lets csvsql write.
    [TestMethod]
    [DataRow("--insert")]
    [DataRow("--execution-option")]
    [DataRow("--no-number-ellipsis")]
    [DataRow("only sqlite works")]
    [DataRow("`--overwrite` CAN LOSE THE FIRST TABLE'S OLD ROWS")]
    [DataRow("so a file that loads ends in a message saying so and exit 1")]
    public void AiHelp_DatabaseTools_AreDocumentedWithTheirLimits(string text)
    {
        string aiHelp = new CsvkitCommand().AiHelp;

        StringAssert.Contains(aiHelp, text);
        Assert.IsFalse(aiHelp.Contains("not yet ported from csvkit", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Run_NullInvocation_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvkitCommand().Run(null!));
    }

    // Measured with csvkit 2.2.0 under Python 3.14.11: cli.py line 207 takes PYTHONIOENCODING whole as -e's default, so a value
    // with an error handler, known or not, or an empty one, is no codec's name for a file or standard input (ADR-0527).
    [TestMethod]
    [DataRow("utf-8:surrogateescape")]
    [DataRow("utf-8:bogus")]
    [DataRow(":replace")]
    [DataRow("")]
    public void Run_IoEncodingThatIsNoCodecName_IsLookupErrorForFileAndStandardInput(string value)
    {
        (int, string, string) refused = (1, string.Empty, $"LookupError: unknown encoding: {value}\n");

        Assert.AreEqual(refused, Run(["csvcut", "-c", "1", "dummy.csv"], ioEncoding: value));
        Assert.AreEqual(refused, Run(["csvcut", "-c", "1"], "a\n1\n", ioEncoding: value));
        Assert.AreEqual((0, "a\n1\n", string.Empty), Run(["csvcut", "-e", "utf-8", "-c", "1"], "a\n1\n", ioEncoding: value));
        Assert.AreEqual((0, "csvcut 2.2.0\n", string.Empty), Run(["csvcut", "-V"], ioEncoding: value));
    }

    // As above: Python looks a codec up by the name without its punctuation, so an empty handler changes nothing.
    [TestMethod]
    [DataRow("utf-8")]
    [DataRow("utf-8:")]
    public void Run_IoEncodingNamingACodec_DecodesWithIt(string value)
    {
        Assert.AreEqual((0, "a\n1\n", string.Empty), Run(["csvcut", "-c", "1", "dummy.csv"], ioEncoding: value));
        Assert.AreEqual((0, "a\n1\n", string.Empty), Run(["csvcut", "-c", "1"], "a\n1\n", ioEncoding: value));
    }

    // As above: CPython cannot start with an encoding it does not know, whatever the tool or its arguments are.
    [TestMethod]
    [DataRow("bogus")]
    [DataRow("bogus:strict")]
    public void Run_IoEncodingThatPythonDoesNotKnow_StopsEveryTool(string value)
    {
        (int, string, string) refused = (1, string.Empty, "LookupError: unknown encoding: bogus\n");

        Assert.AreEqual(refused, Run(["csvcut", "-V"], ioEncoding: value));
        Assert.AreEqual(refused, Run(["csvcut", "-e", "utf-8", "-c", "1", "dummy.csv"], ioEncoding: value));
        Assert.AreEqual(refused, Run(["sql2csv", "--query", "SELECT 1"], ioEncoding: value));
    }

    // csvkit/cli.py:83-84 and 593-611: on Windows only, every argument is expanded before the tool parses it.
    [TestMethod]
    public void Run_WildcardAndVariableOnWindows_RunsTheToolOnTheExpandedArguments()
    {
        (int exitCode, string output, string error) = Run(["csvstack", "%name%[2-3].csv"], isWindows: true);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,2,3\n1,2,3\n1,4,5\n", output);
        Assert.AreEqual(string.Empty, error);
    }

    [TestMethod]
    public void Run_WildcardOffWindows_IsLeftToTheShell()
    {
        (int exitCode, string output, string error) = Run(["csvstack", "dummy[2-3].csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        StringAssert.Contains(error, "dummy[2-3].csv");
    }

    private static (int ExitCode, string Output, string Error) Run(string[] arguments, string standardInput = "", bool isWindows = false, ISqliteFileStore? databaseFiles = null, string? ioEncoding = null)
    {
        CsvkitToolEnvironment environment = new(
            name => name switch { "name" => "dummy", "PYTHONIOENCODING" => ioEncoding, _ => null },
            false,
            false,
            0,
            path => Files.TryGetValue(path, out string? text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : throw new FileNotFoundException(path));
        CsvkitCommand command = new(_ => environment, new FixtureFileSystem(), isWindows, databaseFiles ?? new MemorySqliteFileStore());

        return RunCommand(command, arguments, standardInput);
    }

    private static void AssertRefused((int ExitCode, string Output, string Error) result)
    {
        StringAssert.Contains(result.Error, "attempt to write a readonly database: ");
        Assert.AreEqual(string.Empty, result.Output);
        Assert.AreEqual(1, result.ExitCode);
    }

    private static (int ExitCode, string Output, string Error) RunCommand(CsvkitCommand command, string[] arguments, string standardInput = "")
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = command.Run(new SnipInvocation(arguments, new StringReader(standardInput), output, error, CancellationToken.None));

        return (exitCode, output.ToString(), error.ToString());
    }

    // The fixtures above, all in the current directory.
    private sealed class FixtureFileSystem : IArgumentFileSystem
    {
        public bool Exists(string path) => Files.ContainsKey(path);

        public bool IsDirectory(string path) => path == ".";

        public IReadOnlyList<string> ListNames(string directory) => directory == "." ? [.. Files.Keys] : [];
    }
}
