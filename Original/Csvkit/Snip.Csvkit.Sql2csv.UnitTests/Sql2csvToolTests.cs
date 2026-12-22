namespace Snip.Csvkit.Sql2csv.UnitTests;

/// <summary>
/// sql2csv's options, output and failures, pinned from csvkit 2.2.0's <c>csvkit/utilities/sql2csv.py</c> (line numbers
/// below), its <c>tests/test_utilities/test_sql2csv.py</c>, and SQLAlchemy 2.1.10's error text, as no csvkit binary runs in
/// a lane (ADR-0066).
/// </summary>
[TestClass]
public sealed class Sql2csvToolTests
{
    private const string OperationalErrorLink = "(Background on this error at: https://sqlalche.me/e/21/e3q8)\n";

    [TestMethod]
    public void Run_Query_PrintsTheHeaderAndRows()
    {
        // test_sql2csv.py lines 55-59.
        Assert.AreEqual("question\n54\n", Sql2csvRunner.Query("select 6*9 as question"));
    }

    [TestMethod]
    [DataRow("-H")]
    [DataRow("--no-header-row")]
    public void Run_NoHeaderRow_PrintsRowsOnly(string option)
    {
        Assert.AreEqual("1,2\n", Sql2csvRunner.Query("select 1, 2", option));
    }

    [TestMethod]
    [DataRow("-l")]
    [DataRow("--linenumbers")]
    public void Run_LineNumbers_NumbersEveryLine(string option)
    {
        // test_sql2csv.py lines 129-134.
        Assert.AreEqual("line_number,a\n1,5\n2,6\n", Sql2csvRunner.Query("select 5 as a union all select 6", option));
        Assert.AreEqual("line_number,5\n1,6\n", Sql2csvRunner.Query("select 5 as a union all select 6", option, "-H"));
    }

    /// <summary>CPython 3.14 <c>csv.writer</c>: None is empty, a float its <c>repr()</c>, and <c>bytes</c> their <c>str()</c>.</summary>
    [TestMethod]
    [DataRow("select null, 1, 1.0, 1e16, 1e-5, 9e999, 'a'", ",1,1.0,1e+16,1e-05,inf,a\n")]
    [DataRow("select null", "\"\"\n")]
    [DataRow("select x'00417E7FFF'", "b'\\x00A~\\x7f\\xff'\n")]
    [DataRow("select x'272C'", "\"b\"\"',\"\"\"\n")]
    [DataRow("select 'a,b', 'say \"hi\"', 'two' || char(10) || 'lines'", "\"a,b\",\"say \"\"hi\"\"\",\"two\nlines\"\n")]
    public void Run_Values_ArePrintedAsPythonPrintsThem(string sql, string expected)
    {
        Assert.AreEqual(expected, Sql2csvRunner.Query(sql, "-H"));
    }

    [TestMethod]
    public void Run_DatabaseFile_PrintsItsRowsAndLeavesItByteForByte()
    {
        using Sql2csvRunner files = new();
        string path = files.Write("x.db", Sql2csvRunner.DatabaseWithView);

        Assert.AreEqual("i,r,s,b\n1,1.5,\"x,y\",b'\\x00A\\xff'\n,,,\n", Sql2csvRunner.Query("select * from t", "--db", files.UrlOf("x.db")));
        Assert.AreEqual("1,1.5,\"x,y\",b'\\x00A\\xff'\n,,,\n", Sql2csvRunner.Query("select * from t", "--db", files.UrlOf("x.db"), "-H"));

        CollectionAssert.AreEqual(Sql2csvRunner.DatabaseWithView, File.ReadAllBytes(path));
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFileSystemEntries(Path.GetDirectoryName(path)!));
    }

    [TestMethod]
    public void Run_QueryWithNoRows_PrintsTheHeader()
    {
        Assert.AreEqual("a\n", Sql2csvRunner.Query("select 1 as a where 0"));
    }

    /// <summary>Lines 72, 78-79: --query is stripped and wins over FILE, which wins over standard input.</summary>
    [TestMethod]
    public void Run_QueryFileAndStandardInput_AreTakenInThatOrder()
    {
        using Sql2csvRunner files = new();
        string file = files.Write("q.sql", Sql2csvRunner.Utf8("select 'file'\n"));

        Assert.AreEqual("'query'\nquery\n", Sql2csvRunner.Run([file, "--query", " \u001fselect 'query'\n "], "select 'input'").Output);
        Assert.AreEqual("'file'\nfile\n", Sql2csvRunner.Run([file, "--query", ""], "select 'input'").Output);
        Assert.AreEqual("'input'\ninput\n", Sql2csvRunner.Run([], "select 'input'").Output);
        Assert.AreEqual("'input'\ninput\n", Sql2csvRunner.Run(["-"], "select 'input'").Output);
    }

    [TestMethod]
    [DataRow("-e")]
    [DataRow("--encoding")]
    public void Run_Encoding_DecodesTheFile(string option)
    {
        using Sql2csvRunner files = new();
        string file = files.Write("q.sql", [.. Sql2csvRunner.Utf8("select '"), 0xE9, .. Sql2csvRunner.Utf8("' as a")]);

        Assert.AreEqual((0, "a\n\u00e9\n", string.Empty), Sql2csvRunner.Run([option, "latin1", file]));
        Assert.AreEqual(
            (1, string.Empty, "Your file is not \"utf-8\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n"),
            Sql2csvRunner.Run([file]));
    }

    [TestMethod]
    public void Run_UnknownEncoding_IsPythonsLookupErrorForStandardInputToo()
    {
        Assert.AreEqual((1, string.Empty, "LookupError: unknown encoding: nope\n"), Sql2csvRunner.Run(["-e", "nope"], "select 1"));
    }

    [TestMethod]
    public void Run_NoSql_PrintsNothing()
    {
        Assert.AreEqual((0, string.Empty, string.Empty), Sql2csvRunner.Run([]));
        Assert.AreEqual((0, string.Empty, string.Empty), Sql2csvRunner.Run(["--query", " \n"], "select 1"));
    }

    [TestMethod]
    public void Run_TerminalAndNoQuery_IsAnArgumentError()
    {
        (int exitCode, string output, string error) = Sql2csvRunner.Run([], standardInputIsTerminal: true);

        StringAssert.EndsWith(error, "sql2csv: error: You must provide an input file or piped data.\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
        Assert.AreEqual((0, "1\n1\n", string.Empty), Sql2csvRunner.Run(["--query", "select 1"], standardInputIsTerminal: true));
    }

    /// <summary>Line 11: <c>override_flags</c>.</summary>
    [TestMethod]
    [DataRow("-d", ";")]
    [DataRow("--delimiter", ";")]
    [DataRow("-t")]
    [DataRow("--tabs")]
    [DataRow("-q", "'")]
    [DataRow("--quotechar", "'")]
    [DataRow("-u", "1")]
    [DataRow("--quoting", "1")]
    [DataRow("-b")]
    [DataRow("--no-doublequote")]
    [DataRow("-p", "x")]
    [DataRow("--escapechar", "x")]
    [DataRow("-z", "1")]
    [DataRow("--maxfieldsize", "1")]
    [DataRow("-L", "en_US")]
    [DataRow("--locale", "en_US")]
    [DataRow("-S")]
    [DataRow("--skipinitialspace")]
    [DataRow("--blanks")]
    [DataRow("--null-value", "x")]
    [DataRow("--date-format", "%Y")]
    [DataRow("--datetime-format", "%Y")]
    [DataRow("--no-leading-zeroes")]
    [DataRow("-K", "1")]
    [DataRow("--skip-lines", "1")]
    [DataRow("--add-bom")]
    [DataRow("--zero")]
    public void Run_RemovedCommonOption_IsUnrecognized(params string[] option)
    {
        // FILE first, so that the option's value is not taken for it.
        (int exitCode, string output, string error) = Sql2csvRunner.Run(["q.sql", .. option]);

        StringAssert.EndsWith(error, $"sql2csv: error: unrecognized arguments: {string.Join(' ', option)}\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow("-V")]
    [DataRow("--version")]
    public void Run_Version_PrintsSql2csv220(string option)
    {
        Assert.AreEqual((0, "sql2csv 2.2.0\n", string.Empty), Sql2csvRunner.Run([option]));
    }

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Run_Help_ListsEveryOption(string option)
    {
        (int exitCode, string output, string error) = Sql2csvRunner.Run([option]);

        StringAssert.StartsWith(output, "usage: sql2csv [-h] [-v] [-l] [-V] [--db CONNECTION_STRING]\n");
        foreach (string text in new[] { "[FILE]", "--engine-option ENGINE_OPTION ENGINE_OPTION", "--execution-option EXECUTION_OPTION EXECUTION_OPTION", "--query QUERY", "-e, --encoding ENCODING", "-H, --no-header-row", "Execute a SQL query on a database and output the result to a CSV file." })
        {
            StringAssert.Contains(output, text);
        }

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_OptionPairs_AreCheckedAsSqlalchemyChecksThem()
    {
        Assert.AreEqual("1\n1\n", Sql2csvRunner.Query("select 1", "--engine-option", "pool_size", "3", "--execution-option", "stream_results", "False", "--execution-option", "isolation_level", "SERIALIZABLE"));
        Assert.AreEqual((1, string.Empty, "ArgumentError: Invalid value 'NOPE' for isolation_level. Valid isolation levels for 'sqlite' are READ UNCOMMITTED, SERIALIZABLE, AUTOCOMMIT\n"), Sql2csvRunner.Run(["--execution-option", "isolation_level", "nope", "--query", "select 1"]));
        StringAssert.StartsWith(Sql2csvRunner.Run(["--engine-option", "nope", "1", "--query", "select 1"]).Error, "TypeError: Invalid argument(s) 'nope' sent to create_engine()");
        StringAssert.EndsWith(Sql2csvRunner.Run(["--execution-option", "a"]).Error, "sql2csv: error: argument --execution-option: expected 2 arguments\n");
    }

    [TestMethod]
    public void Run_SqlError_EndsInSqlalchemysErrorAndExits1()
    {
        const string Text = "(sqlite3.OperationalError) no such table: missing\n[SQL: select * from missing]\n" + OperationalErrorLink;

        Assert.AreEqual((1, string.Empty, "OperationalError: " + Text), Sql2csvRunner.Run(["--query", "select * from missing"]));
        Assert.AreEqual((1, string.Empty, "sqlalchemy.exc.OperationalError: " + Text), Sql2csvRunner.Run(["-v", "--query", "select * from missing"]));
        Assert.AreEqual((1, string.Empty, "sqlalchemy.exc.OperationalError: " + Text), Sql2csvRunner.Run(["--verbose", "--query", "select * from missing"]));
    }

    [TestMethod]
    public void Run_TwoStatements_RunsNeither()
    {
        (int exitCode, string output, string error) = Sql2csvRunner.Run(["--query", "select 1; select 2"]);

        StringAssert.StartsWith(error, "ProgrammingError: (sqlite3.ProgrammingError) You can only execute one statement at a time.\n[SQL: select 1; select 2]\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    /// <summary>Lines 60-67: csvkit's own ImportError. No part of the URL is shown.</summary>
    [TestMethod]
    [DataRow("postgresql://bob:s3cret@host/db")]
    [DataRow("mysql://bob:s3cret@host/db")]
    public void Run_AnotherDatabase_IsCsvkitsImportErrorWithoutTheUrl(string url)
    {
        (int exitCode, string output, string error) = Sql2csvRunner.Run(["-v", "--db", url, "--query", "select 1"]);

        StringAssert.StartsWith(error, "ImportError: You don't appear to have the necessary database backend installed for connection string you're trying to use. Available backends include:\n\nPostgreSQL:\tpip install psycopg2\n");
        Assert.IsFalse(error.Contains("s3cret", StringComparison.Ordinal));
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FileThatIsNoDatabase_NamesTheQueryAndLeavesTheFile()
    {
        using Sql2csvRunner files = new();
        byte[] text = Sql2csvRunner.Utf8(new string('x', 2000));
        string path = files.Write("x.db", text);

        (int exitCode, string output, string error) = Sql2csvRunner.Run(["--db", files.UrlOf("x.db")], "select 1");

        Assert.AreEqual("DatabaseError: (sqlite3.DatabaseError) file is not a database\n[SQL: select 1]\n(Background on this error at: https://sqlalche.me/e/21/4xp6)\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
        CollectionAssert.AreEqual(text, File.ReadAllBytes(path));
    }

    /// <summary>Lines 69 and 76: the connection is made, and so the file created, before FILE is opened.</summary>
    [TestMethod]
    public void Run_MissingSqlFile_HasCreatedTheDatabaseAlready()
    {
        using Sql2csvRunner files = new();

        (int exitCode, _, string error) = Sql2csvRunner.Run(["--db", files.UrlOf("new.db"), "missing.sql"]);

        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.sql'\n", error);
        Assert.AreEqual(1, exitCode);
        Assert.IsEmpty(File.ReadAllBytes(files.PathOf("new.db")));
    }

    /// <summary>ADR-0179: sql2csv never commits, so Python's <c>sqlite3</c> keeps a CREATE and undoes an INSERT.</summary>
    [TestMethod]
    public void Run_ChangingStatements_KeepsCreateAndUndoesInsertAndDelete()
    {
        using Sql2csvRunner files = new();
        string url = files.UrlOf("x.db");

        Assert.AreEqual(string.Empty, Sql2csvRunner.Query("create table t as select 7 as a", "--db", url));
        byte[] created = File.ReadAllBytes(files.PathOf("x.db"));
        Assert.AreEqual(string.Empty, Sql2csvRunner.Query("insert into t values (8)", "--db", url));
        Assert.AreEqual(string.Empty, Sql2csvRunner.Query("delete from t", "--db", url));

        Assert.AreEqual("a\n7\n", Sql2csvRunner.Query("select * from t", "--db", url));
        CollectionAssert.AreEqual(created, File.ReadAllBytes(files.PathOf("x.db")));
    }

    [TestMethod]
    public void Run_InTheProcessesSurroundings_PrintsTheVersion()
    {
        using StringWriter output = new();

        Assert.AreEqual(0, Sql2csvTool.Run(["-V"], TextReader.Null, output, TextWriter.Null));
        Assert.AreEqual("sql2csv 2.2.0\n", output.ToString());
    }

    [TestMethod]
    public void Run_NullArguments_Throw()
    {
        TextWriter none = TextWriter.Null;

        Assert.ThrowsExactly<ArgumentNullException>(() => Sql2csvTool.Run([], null!, none, none));
        Assert.ThrowsExactly<ArgumentNullException>(() => Sql2csvTool.Run([], TextReader.Null, null!, none));
        Assert.ThrowsExactly<ArgumentNullException>(() => Sql2csvTool.Run([], TextReader.Null, none, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => Sql2csvTool.Run([], TextReader.Null, none, none, null!));
    }
}
