using Snip.Csvkit.Csvsql.Execution;

namespace Snip.Csvkit.Csvsql.UnitTests;

/// <summary>
/// csvsql with no connection, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvsql.py</c> (<c>main</c> and
/// <c>_failsafe_main</c>'s no-connection branch, lines 100-242), its <c>tests/test_utilities/test_csvsql.py</c> and
/// <c>csvkit/cli.py</c>, since no csvkit binary runs in a lane (ADR-0066). The statements are agate-sql 0.7.3's
/// <c>to_sql_create_statement</c> as <c>Snip.Csvkit.Agatesql</c> pins it, each followed by <c>\n</c> (csvsql.py line 242).
/// </summary>
[TestClass]
public sealed class CsvsqlToolTests
{
    private const string Dummy = "CREATE TABLE dummy (\n\ta BOOLEAN NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n";

    private const string Usage = "usage: csvsql [-h]";

    [TestMethod]
    public void Run_TablesFoo_PrintsTestCreateTablesStatement()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["--tables", "foo", "examples/testfixed_converted.csv"]);

        // test_csvsql.py lines 84-98.
        Assert.AreEqual("CREATE TABLE foo (\n\ttext VARCHAR NOT NULL, \n\tdate DATE, \n\tinteger DECIMAL, \n\tboolean BOOLEAN, \n\tfloat DECIMAL, \n\ttime DATETIME, \n\tdatetime TIMESTAMP, \n\tempty_column BOOLEAN\n);\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-I", DisplayName = "-I (test_csvsql.py lines 128-142)")]
    [DataRow("--no-inference", DisplayName = "--no-inference")]
    public void Run_NoInference_MakesEveryColumnVarchar(string option)
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--tables", "foo", option, "examples/testfixed_converted.csv"]);

        Assert.AreEqual("CREATE TABLE foo (\n\ttext VARCHAR NOT NULL, \n\tdate VARCHAR, \n\tinteger VARCHAR, \n\tboolean VARCHAR, \n\tfloat VARCHAR, \n\ttime VARCHAR, \n\tdatetime VARCHAR, \n\tempty_column VARCHAR\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_OneFile_NamesTheTableAfterTheFileStem()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["examples/dummy.csv"]);

        Assert.AreEqual(Dummy, output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_SeveralFiles_PrintsOneStatementPerFileInOrder()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["examples/dummy.csv", "examples/no_header_row.csv", "-H"]);

        Assert.AreEqual(
            "CREATE TABLE dummy (\n\ta VARCHAR NOT NULL, \n\tb VARCHAR NOT NULL, \n\tc VARCHAR NOT NULL\n);\n"
            + "CREATE TABLE no_header_row (\n\ta BOOLEAN NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n",
            output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TablesShorterThanFiles_NamesTheRestAfterTheirFiles()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--tables", "first", "examples/dummy.csv", "examples/dummy.csv"]);

        Assert.AreEqual(Dummy.Replace("dummy", "first", StringComparison.Ordinal) + Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TablesNamesEveryFile_UsesEachNameInOrder()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--tables", "one,two", "examples/dummy.csv", "examples/dummy.csv"]);

        Assert.AreEqual(Dummy.Replace("dummy", "one", StringComparison.Ordinal) + Dummy.Replace("dummy", "two", StringComparison.Ordinal), output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_StandardInput_NamesTheTableStdin()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run([], "a,b,c\n4,2,3\n");

        Assert.AreEqual("CREATE TABLE stdin (\n\ta DECIMAL NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputWithTables_UsesTheGivenName()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--tables", "foo"], "a,b,c\n4,2,3\n");

        // test_csvsql.py lines 166-178.
        Assert.AreEqual("CREATE TABLE foo (\n\ta DECIMAL NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_DashAndFile_NamesStdinThenTheFile()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["-", "examples/dummy.csv"], "a,b,c\n1,2,3\n");

        // test_csvsql.py lines 182-191.
        Assert.AreEqual(Dummy.Replace("dummy", "stdin", StringComparison.Ordinal) + Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputTwice_ReadsItOnceAndWarnsWhenSniffingTheEmptyRest()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["-", "-"], "a,b,c\n1,2,3\n");

        Assert.AreEqual(Dummy.Replace("dummy", "stdin", StringComparison.Ordinal), output);
        Assert.AreEqual("agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("examples/empty.csv", DisplayName = "An empty file (tests/utils.py EmptyFileTests)")]
    [DataRow("header-only.csv", DisplayName = "A header with no rows: Table.__len__ is 0, so if table: is false (line 206)")]
    public void Run_NoRows_PrintsNothing(string path)
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run([path]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Blanks_KeepsBlankValuesAsText()
    {
        (int exitCode, string withoutBlanks, _) = CsvsqlRunner.Run(["--tables", "foo", "examples/blanks.csv"]);
        (_, string withBlanks, _) = CsvsqlRunner.Run(["--tables", "foo", "--blanks", "examples/blanks.csv"]);

        // test_csvsql.py lines 100-126.
        Assert.AreEqual("CREATE TABLE foo (\n\ta BOOLEAN, \n\tb BOOLEAN, \n\tc BOOLEAN, \n\td BOOLEAN, \n\te BOOLEAN, \n\tf BOOLEAN\n);\n", withoutBlanks);
        Assert.AreEqual("CREATE TABLE foo (\n\ta VARCHAR NOT NULL, \n\tb VARCHAR NOT NULL, \n\tc VARCHAR NOT NULL, \n\td VARCHAR NOT NULL, \n\te VARCHAR NOT NULL, \n\tf VARCHAR NOT NULL\n);\n", withBlanks);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-H", DisplayName = "-H (test_csvsql.py lines 144-153)")]
    [DataRow("--no-header-row", DisplayName = "--no-header-row")]
    public void Run_NoHeaderRow_NamesColumnsAbcWithoutWarning(string option)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["--tables", "foo", option, "examples/no_header_row.csv"]);

        Assert.AreEqual("CREATE TABLE foo (\n\ta BOOLEAN NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL\n);\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-l", DisplayName = "-l only reaches the query writer (test_csvsql.py lines 155-164)")]
    [DataRow("--linenumbers", DisplayName = "--linenumbers")]
    [DataRow("--zero", DisplayName = "--zero is never read")]
    [DataRow("-v", DisplayName = "-v")]
    [DataRow("-S", DisplayName = "-S")]
    public void Run_OptionsTheStatementDoesNotRead_LeaveItUnchanged(string option)
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run([option, "examples/dummy.csv"]);

        Assert.AreEqual(Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-i", DisplayName = "-i")]
    [DataRow("--dialect", DisplayName = "--dialect")]
    [DataRow("--dia", DisplayName = "--dia, a unique prefix")]
    public void Run_DialectSqlite_CompilesWithSqlitesTypesAndQuoting(string option)
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run([option, "sqlite", "names.csv"]);

        Assert.AreEqual("CREATE TABLE names (\n\t\"order\" VARCHAR NOT NULL, \n\t\"Amount\" FLOAT NOT NULL\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_NoConstraints_DropsNotNull()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--no-constraints", "examples/dummy.csv"]);

        Assert.AreEqual("CREATE TABLE dummy (\n\ta BOOLEAN, \n\tb DECIMAL, \n\tc DECIMAL\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_UniqueConstraint_AddsTheUniqueClauseInTheOrderNamed()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--unique-constraint", "c,a", "examples/dummy.csv"]);

        Assert.AreEqual("CREATE TABLE dummy (\n\ta BOOLEAN NOT NULL, \n\tb DECIMAL NOT NULL, \n\tc DECIMAL NOT NULL, \n\tUNIQUE (c, a)\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_UniqueConstraintOnAMissingColumn_ReportsConstraintColumnNotFoundError()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["--unique-constraint", "z", "examples/dummy.csv"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("ConstraintColumnNotFoundError: Can't create UniqueConstraint on table 'dummy': no column named 'z' is present.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_DbSchema_QualifiesTheTableName()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--db-schema", "s", "examples/dummy.csv"]);

        Assert.AreEqual(Dummy.Replace("TABLE dummy", "TABLE s.dummy", StringComparison.Ordinal), output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-K", "1", "skip.csv" }, DisplayName = "-K skips lines before the header in from_csv")]
    [DataRow(new[] { "-y", "0", "skip.csv", "--skip-lines", "1" }, DisplayName = "-y 0 does not sniff")]
    [DataRow(new[] { "--snifflimit", "-1", "--skip-lines=1", "skip.csv" }, DisplayName = "--snifflimit -1 sniffs the whole file (csvsql.py line 191)")]
    [DataRow(new[] { "-d", ",", "-q", "\"", "-K1", "skip.csv" }, DisplayName = "-d and -q")]
    [DataRow(new[] { "-u", "0", "-b", "-p", "\\", "-z", "100", "-K", "1", "skip.csv" }, DisplayName = "-u, -b, -p and -z")]
    [DataRow(new[] { "-e", "utf-8", "-L", "en_US", "-K", "1", "skip.csv" }, DisplayName = "-e and -L")]
    [DataRow(new[] { "--date-format", "%Y", "--datetime-format", "%Y", "--no-leading-zeroes", "-K", "1", "skip.csv" }, DisplayName = "--date-format, --datetime-format and --no-leading-zeroes")]
    [DataRow(new[] { "-K", "1", "skip.csv", "--null-value", "z" }, DisplayName = "--null-value (nargs=+, so FILE goes first)")]
    [DataRow(new[] { "--min-col-len", "5", "--col-len-multiplier", "3", "-K", "1", "skip.csv" }, DisplayName = "--min-col-len and --col-len-multiplier: to_sql_create_statement does not pass them")]
    public void Run_ReaderAndTypeOptions_ReachTheTable(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(arguments);

        Assert.AreEqual("CREATE TABLE skip (\n\tname VARCHAR NOT NULL, \n\tn DECIMAL NOT NULL\n);\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Tabs_ReadsTheFileTabDelimited()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["-t", "examples/dummy.csv"]);

        // One column; "1,2,3" parses as the number 123 under en_US grouping, so it is DECIMAL.
        Assert.AreEqual("CREATE TABLE dummy (\n\t\"a,b,c\" DECIMAL NOT NULL\n);\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_AddBom_WritesTheByteOrderMarkFirst()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["--add-bom", "examples/dummy.csv"]);

        Assert.AreEqual("\uFEFF" + Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_MissingSecondFile_PrintsTheFirstStatementThenTheError()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["examples/dummy.csv", "missing.csv"]);

        Assert.AreEqual(Dummy, output);
        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_UnknownEncodingOnStandardInput_ReportsLookupErrorBeforeReading()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["-e", "nope"], "a\n1\n");

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("LookupError: unknown encoding: nope\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("-V", DisplayName = "-V")]
    [DataRow("--version", DisplayName = "--version")]
    [DataRow("--vers", DisplayName = "--vers, a unique prefix")]
    public void Run_Version_PrintsCsvsql220(string option)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run([option]);

        // csvkit/cli.py lines 265-267: version='%(prog)s 2.2.0'.
        Assert.AreEqual("csvsql 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_DescribesCsvsqlsOwnOptions()
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(["-h"]);

        Assert.StartsWith(Usage, output);
        Assert.Contains("\n\nGenerate SQL statements for one or more CSV files, or execute those statements\ndirectly on a database, and execute one or more SQL queries.\n", output);
        Assert.Contains("-i, --dialect {mssql,mysql,oracle,postgresql,sqlite}", output);
        Assert.Contains("--engine-option ENGINE_OPTION ENGINE_OPTION", output);
        Assert.Contains("--query QUERIES", output);
        Assert.Contains("--linenumbers", output);
        Assert.Contains("--add-bom", output);
        Assert.Contains("--zero", output);
        Assert.Contains("--col-len-multiplier COL_LEN_MULTIPLIER", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--db", "sqlite:///:memory:", "--dialect", "sqlite" }, "The --dialect option is only valid when neither --db nor --query are specified.", DisplayName = "--dialect with --db (test_csvsql.py lines 24-27)")]
    [DataRow(new[] { "--query", "select 1", "-i", "sqlite" }, "The --dialect option is only valid when neither --db nor --query are specified.", DisplayName = "--dialect with --query")]
    [DataRow(new[] { "--insert" }, "The --insert option is only valid when either --db or --query is specified.", DisplayName = "--insert alone (lines 28-31)")]
    [DataRow(new[] { "--db", "", "--insert" }, "The --insert option is only valid when either --db or --query is specified.", DisplayName = "an empty --db is no connection")]
    [DataRow(new[] { "--db", "sqlite:///:memory:", "--insert", "--no-create", "--overwrite" }, "The --overwrite option is only valid if --no-create is not specified.", DisplayName = "--overwrite with --no-create (lines 32-35)")]
    [DataRow(new[] { "--db", "sqlite:///:memory:", "--insert", "--no-create", "--create-if-not-exists" }, "The --no-create and --create-if-not-exists options are mutually exclusive.", DisplayName = "--no-create with --create-if-not-exists (lines 36-39)")]
    [DataRow(new[] { "--query", "select 1", "--no-create", "--create-if-not-exists" }, "The --no-create and --create-if-not-exists options are mutually exclusive.", DisplayName = "--query turns --insert on, so only the exclusion fails")]
    [DataRow(new[] { "--no-create" }, "The --no-create option is only valid if --insert is also specified.", DisplayName = "--no-create (test_insert_options, lines 44-58)")]
    [DataRow(new[] { "--create-if-not-exists" }, "The --create-if-not-exists option is only valid if --insert is also specified.", DisplayName = "--create-if-not-exists")]
    [DataRow(new[] { "--overwrite" }, "The --overwrite option is only valid if --insert is also specified.", DisplayName = "--overwrite")]
    [DataRow(new[] { "--overwrite", "--no-create" }, "The --no-create option is only valid if --insert is also specified.", DisplayName = "--no-create is checked before --overwrite")]
    [DataRow(new[] { "--before-insert", "select 1" }, "The --before-insert option is only valid if --insert is also specified.", DisplayName = "--before-insert")]
    [DataRow(new[] { "--after-insert", "select 1" }, "The --after-insert option is only valid if --insert is also specified.", DisplayName = "--after-insert")]
    [DataRow(new[] { "--chunk-size", "1" }, "The --chunk-size option is only valid if --insert is also specified.", DisplayName = "--chunk-size")]
    [DataRow(new[] { "--db", "x", "--no-create", "--create-if-not-exists" }, "The --no-create option is only valid if --insert is also specified.", DisplayName = "--db alone does not turn --insert on")]
    public void Run_MainCheckFails_PrintsUsageThenTheErrorAndExits2(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run([.. arguments, "examples/dummy.csv"]);

        Assert.StartsWith(Usage, error);
        Assert.EndsWith($"\ncsvsql: error: {message}\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--before-insert", "" }, DisplayName = "an empty --before-insert is false")]
    [DataRow(new[] { "--after-insert", "" }, DisplayName = "an empty --after-insert is false")]
    [DataRow(new[] { "--chunk-size", "0" }, DisplayName = "--chunk-size 0 is false")]
    [DataRow(new[] { "--tables", "" }, DisplayName = "an empty --tables names nothing")]
    [DataRow(new[] { "--unique-constraint", "" }, DisplayName = "an empty --unique-constraint adds nothing")]
    [DataRow(new[] { "--db", "" }, DisplayName = "an empty --db is no connection")]
    [DataRow(new[] { "--prefix", "OR IGNORE", "--engine-option", "a", "1", "--sql-delimiter", "|" }, DisplayName = "the connection's options are ignored without one")]
    public void Run_FalseValues_PassTheChecks(string[] arguments)
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run([.. arguments, "examples/dummy.csv"]);

        Assert.AreEqual(Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], DisplayName = "no FILE")]
    [DataRow(new[] { "-" }, DisplayName = "FILE -")]
    public void Run_TerminalAndNoFile_ReportsNoInputError(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(arguments, standardInputIsTerminal: true);

        // csvsql.py lines 101-102.
        Assert.StartsWith(Usage, error);
        Assert.EndsWith("\ncsvsql: error: You must provide an input file or piped data.\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalWithAFile_ReadsTheFile()
    {
        (int exitCode, string output, _) = CsvsqlRunner.Run(["examples/dummy.csv"], standardInputIsTerminal: true);

        Assert.AreEqual(Dummy, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TerminalWithInsertAndNoFile_ReportsNoInputFirst()
    {
        (_, _, string error) = CsvsqlRunner.Run(["--insert"], standardInputIsTerminal: true);

        Assert.EndsWith("\ncsvsql: error: You must provide an input file or piped data.\n", error);
    }

    [TestMethod]
    [DataRow(new[] { "-i", "db2" }, "argument -i/--dialect: invalid choice: 'db2' (choose from 'mssql', 'mysql', 'oracle', 'postgresql', 'sqlite')", DisplayName = "a dialect not in DIALECTS (csvsql.py line 16)")]
    [DataRow(new[] { "--d", "x" }, "ambiguous option: --d could match --delimiter, --date-format, --datetime-format, --dialect, --db, --db-schema", DisplayName = "--d is ambiguous")]
    [DataRow(new[] { "--no-c" }, "ambiguous option: --no-c could match --no-constraints, --no-create", DisplayName = "--no-c is ambiguous")]
    [DataRow(new[] { "--tab" }, "ambiguous option: --tab could match --tabs, --tables", DisplayName = "--tab is ambiguous")]
    [DataRow(new[] { "--engine-option", "a" }, "argument --engine-option: expected 2 arguments", DisplayName = "--engine-option takes a pair")]
    [DataRow(new[] { "--chunk-size", "x" }, "argument --chunk-size: invalid int value: 'x'", DisplayName = "--chunk-size is an int")]
    [DataRow(new[] { "--min-col-len", "1.5" }, "argument --min-col-len: invalid int value: '1.5'", DisplayName = "--min-col-len is an int")]
    [DataRow(new[] { "--col-len-multiplier", "x" }, "argument --col-len-multiplier: invalid int value: 'x'", DisplayName = "--col-len-multiplier is an int")]
    [DataRow(new[] { "-y", "x" }, "argument -y/--snifflimit: invalid int value: 'x'", DisplayName = "-y is an int")]
    [DataRow(new[] { "-f" }, "unrecognized arguments: -f", DisplayName = "-f does not exist")]
    [DataRow(new[] { "a.csv", "--insert", "b.csv", "-" }, "unrecognized arguments: b.csv -", DisplayName = "FILE ... is consumed once, so files after an option are extras")]
    public void Run_ArgparseError_PrintsUsageThenTheErrorAndExits2(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvsqlRunner.Run(arguments);

        Assert.StartsWith(Usage, error);
        Assert.EndsWith($"\ncsvsql: error: {message}\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_DbWithTheDefaultRunner_RunsTheQuery()
    {
        Assert.AreEqual((0, "b,c\n2.0,3.0\n", string.Empty), CsvsqlRunner.Run(["--query", "select b, c from dummy", "examples/dummy.csv"]));
    }

    /// <summary>SQLite reads a column named <c>rowid</c> or <c>oid</c> as that column, and the rowid by its other names (observed, sqlite3 3.50.4).</summary>
    [TestMethod]
    [DataRow("select rowid, oid, name from rowid order by oid desc", "rowid.csv", "rowid,rowid,name\n20.0,2,b\n10.0,1,a\n")]
    [DataRow("select rowid, oid, name from oid", "oid.csv", "rowid,oid,name\n1,10.0,a\n2,20.0,b\n")]
    [DataRow("select * from rowid", "rowid.csv", "rowid,name\n10.0,a\n20.0,b\n")]
    [DataRow("select rowid, b from dummy", "examples/dummy.csv", "rowid,b\n1,2.0\n")]
    public void Run_QueryOfRowIds_ReadsTheColumnOfThatNameElseTheRowId(string query, string file, string expected)
    {
        Assert.AreEqual((0, expected, string.Empty), CsvsqlRunner.Run(["--query", query, file]));
    }

    [TestMethod]
    public void Run_Db_HandsTheRunToTheConnectionRunner()
    {
        RecordingConnectionRunner runner = new();

        (int exitCode, string output, _) = CsvsqlRunner.Run(["--db", "sqlite:///f.db", "--insert", "-l", "--tables", "t", "-", "examples/dummy.csv"], runner, "a\n1\n");

        CsvsqlConnectionRun run = runner.Run!;
        Assert.AreEqual("sqlite:///f.db", run.Options.ConnectionString);
        Assert.IsTrue(run.Options.Insert);
        Assert.IsTrue(run.LineNumbers);
        CollectionAssert.AreEqual(new[] { "-", "examples/dummy.csv" }, run.Inputs.Select(input => input.Path).ToArray());
        Assert.AreEqual("t", run.TableNames.Next(run.Inputs[0].Path));
        Assert.AreEqual("dummy", run.TableNames.Next(run.Inputs[1].Path));
        Assert.HasCount(3, run.TableReader.Read(run.Inputs[1]).ColumnNames);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_QueryWithoutDb_ConnectsToInMemorySqliteAndInserts()
    {
        RecordingConnectionRunner runner = new();

        (int exitCode, _, _) = CsvsqlRunner.Run(["--query", "select 1"], runner);

        CsvsqlConnectionRun run = runner.Run!;
        Assert.AreEqual("sqlite:///:memory:", run.Options.ConnectionString);
        Assert.IsTrue(run.Options.Insert);
        Assert.IsFalse(run.LineNumbers);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_NullStreams_Throw()
    {
        CsvsqlStreams streams = new(TextReader.Null, TextWriter.Null, TextWriter.Null);
        Arguments.Input.CsvkitToolEnvironment environment = new(_ => null, false, false, 0, File.OpenRead);

        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlTool.Run([], streams with { Input = null! }, environment, CsvsqlConnectionRunners.Default, CsvsqlRunner.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlTool.Run([], streams with { Output = null! }, environment, CsvsqlConnectionRunners.Default, CsvsqlRunner.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlTool.Run([], streams with { Error = null! }, environment, CsvsqlConnectionRunners.Default, CsvsqlRunner.Clock));
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvsqlTool.Run([], streams, null!, CsvsqlConnectionRunners.Default, CsvsqlRunner.Clock));
    }

    [TestMethod]
    public void Run_PublicOverloads_ParseAndAnswerVersion()
    {
        using StringWriter output = new();

        int exitCode = CsvsqlTool.Run(["-V"], TextReader.Null, output, TextWriter.Null);

        Assert.AreEqual("csvsql 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }
}
