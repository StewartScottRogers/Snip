namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary>
/// csvsort's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvsort.py</c> and <c>csvkit/cli.py</c> and agate
/// 1.14.2's <c>Table.from_csv</c>, <c>Table.order_by</c> and <c>Table.to_csv</c>, since no csvkit binary runs in a lane.
/// people.csv is <c>name,age,joined</c> over bob 30 2020-01-05, Alice 25 2019-03-01, carol (no age) 2021-07-09,
/// dave 25 (no date) and Eve 4 2018-12-31: name infers as Text, age as Number and joined as Date.
/// </summary>
[TestClass]
public sealed class CsvsortToolTests
{
    private const string Header = "name,age,joined\n";
    private const string Alice = "Alice,25,2019-03-01\n";
    private const string Bob = "bob,30,2020-01-05\n";
    private const string Carol = "carol,,2021-07-09\n";
    private const string Dave = "dave,25,\n";
    private const string Eve = "Eve,4,2018-12-31\n";

    [TestMethod]
    [DataRow(new[] { "people.csv" }, Header + Alice + Eve + Bob + Carol + Dave, DisplayName = "No -c sorts by every column; text by code point (csvsort.py lines 62-66)")]
    [DataRow(new[] { "-c", "age", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "-c by name: numbers, ties in input order, nulls last (order_by.py line 36, utils.py NullOrder)")]
    [DataRow(new[] { "--columns", "2", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "--columns by 1-based index")]
    [DataRow(new[] { "-c", "age", "-r", "people.csv" }, Header + Carol + Bob + Alice + Dave + Eve, DisplayName = "-r descends, nulls first, ties keep input order (sorted(reverse=True))")]
    [DataRow(new[] { "-c", "3", "--reverse", "people.csv" }, Header + Dave + Carol + Bob + Alice + Eve, DisplayName = "--reverse on dates")]
    [DataRow(new[] { "-c", "joined", "people.csv" }, Header + Eve + Alice + Bob + Carol + Dave, DisplayName = "Dates sort by date, a null last")]
    [DataRow(new[] { "-c", "name", "-i", "people.csv" }, Header + Alice + Bob + Carol + Dave + Eve, DisplayName = "-i upper-cases strings in the key (csvsort.py lines 8-16)")]
    [DataRow(new[] { "-c", "name", "--ignore-case", "-r", "people.csv" }, Header + Eve + Dave + Carol + Bob + Alice, DisplayName = "--ignore-case with -r")]
    [DataRow(new[] { "-c", "age,name", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "-c with several columns sorts by each in turn (a tuple key)")]
    [DataRow(new[] { "-c", "2-3", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "-c with a range")]
    [DataRow(new[] { "--zero", "-c", "1", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "--zero counts columns from 0 (cli.py get_column_offset)")]
    [DataRow(new[] { "-I", "-c", "age", "people.csv" }, Header + Alice + Dave + Bob + Eve + Carol, DisplayName = "-I keeps every column Text: ages sort as strings, the empty one still null")]
    [DataRow(new[] { "--no-inference", "-c", "joined", "-r", "people.csv" }, Header + Dave + Carol + Bob + Alice + Eve, DisplayName = "--no-inference with -r")]
    [DataRow(new[] { "--blanks", "-c", "age", "people.csv" }, Header + Carol + Alice + Dave + Bob + Eve, DisplayName = "--blanks keeps \"\" a value, so age is Text and \"\" sorts first")]
    [DataRow(new[] { "--null-value", "30", "-c", "age", "people.csv" }, Header + Eve + Alice + Dave + "bob,,2020-01-05\n" + Carol, DisplayName = "--null-value makes 30 null, written empty")]
    [DataRow(new[] { "-l", "-c", "age", "people.csv" }, "line_number," + Header + "1," + Eve + "2," + Alice + "3," + Dave + "4," + Bob + "5," + Carol, DisplayName = "-l numbers the sorted rows (agate Writer)")]
    [DataRow(new[] { "--linenumbers", "-c", "9", "--zero", "-n", "people.csv" }, "  0: name\n  1: age\n  2: joined\n", DisplayName = "-n with --zero lists names from 0 and ignores -c")]
    [DataRow(new[] { "--names", "people.csv" }, "  1: name\n  2: age\n  3: joined\n", DisplayName = "--names lists the columns (cli.py print_column_names)")]
    [DataRow(new[] { "--add-bom", "-c", "age", "people.csv" }, "\uFEFF" + Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "--add-bom")]
    [DataRow(new[] { "-K", "1", "skip.csv" }, "n,v\na,1\nb,2\n", DisplayName = "-K skips lines before the header (from_csv.py lines 56-59)")]
    [DataRow(new[] { "--skip-lines", "9", "-y", "0", "skip.csv" }, "\n", DisplayName = "--skip-lines past the end leaves an empty table")]
    [DataRow(new[] { "semicolon.csv" }, "a,b\n1,y\n2,x\n", DisplayName = "The default -y 1024 sniffs the ; delimiter (from_csv.py lines 69-83)")]
    [DataRow(new[] { "-y", "-1", "semicolon.csv" }, "a,b\n1,y\n2,x\n", DisplayName = "-y -1 sniffs the whole input")]
    [DataRow(new[] { "-y", "0", "semicolon.csv" }, "a;b\n1;y\n2;x\n", DisplayName = "-y 0 does not sniff: one column of text")]
    [DataRow(new[] { "--snifflimit", "-5", "semicolon.csv" }, "a;b\n1;y\n2;x\n", DisplayName = "--snifflimit below -1 does not sniff either")]
    [DataRow(new[] { "-y", "0", "-d", ";", "semicolon.csv" }, "a,b\n1,y\n2,x\n", DisplayName = "-d gives the delimiter")]
    [DataRow(new[] { "--delimiter", "|", "semicolon.csv" }, "a;b\n1;y\n2;x\n", DisplayName = "A given --delimiter overrides the sniffed ; (csv.reader keyword arguments over the dialect)")]
    [DataRow(new[] { "-e", "latin-1", "latin1.csv" }, "n,v\na,1\n\u00E9,2\n", DisplayName = "-e decodes the file")]
    [DataRow(new[] { "--encoding", "latin-1", "-r", "latin1.csv" }, "n,v\n\u00E9,2\na,1\n", DisplayName = "--encoding with -r")]
    [DataRow(new[] { "-z", "100", "-S", "-q", "'", "-u", "0", "-b", "-p", "\\", "--zero", "-v", "-L", "en_US", "--no-leading-zeroes", "--date-format", "%Y-%m-%d", "--datetime-format", "%Y", "-c", "1", "people.csv" }, Header + Eve + Alice + Dave + Bob + Carol, DisplayName = "The other common options read people.csv the same")]
    public void Run_File_SortsAsCsvsortDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], "n,v\nb,2\na,1\n", "n,v\na,1\nb,2\n", DisplayName = "No FILE reads standard input")]
    [DataRow(new[] { "-" }, "n,v\nb,2\na,1\n", "n,v\na,1\nb,2\n", DisplayName = "- reads standard input")]
    [DataRow(new[] { "-t" }, "n\tv\nb\t2\na\t1\n", "n,v\na,1\nb,2\n", DisplayName = "-t reads tabs")]
    [DataRow(new[] { "--tabs", "-y", "0" }, "n\tv\nb\t2\na\t1\n", "n,v\na,1\nb,2\n", DisplayName = "--tabs without sniffing")]
    [DataRow(new[] { "-c", "f" }, "f,n\ntrue,1\nfalse,2\n,3\nyes,4\n", "f,n\nFalse,2\nTrue,1\nTrue,4\n,3\n", DisplayName = "Booleans: False before True, written True/False (base.py csvify)")]
    [DataRow(new[] { "-c", "t" }, "t,n\n1:30,a\n45s,b\n2 days,c\n", "t,n\n0:00:45,b\n0:01:30,a\n\"2 days, 0:00:00\",c\n", DisplayName = "Time deltas sort by length, written as str(timedelta)")]
    [DataRow(new[] { "-c", "d" }, "d,n\n2020-01-02 10:00,a\n2020-01-02 09:30,b\n2019-12-31 23:00,c\n", "d,n\n2019-12-31T23:00:00,c\n2020-01-02T09:30:00,b\n2020-01-02T10:00:00,a\n", DisplayName = "Date-times sort by instant, written in isoformat with T (date_time.py csvify)")]
    [DataRow(new[] { "-c", "x" }, "x,n\n1.5,a\n-2,b\n10,c\n0,d\n-0.0,e\n", "x,n\n-2,b\n0,d\n-0.0,e\n1.5,a\n10,c\n", DisplayName = "Numbers sort numerically; 0 equals -0.0 and keeps its place")]
    [DataRow(new[] { "-c", "x" }, "x,n\n\"1,000\",a\n2e3,b\n$5,c\n", "x,n\n5,c\n1000,a\n2E+3,b\n", DisplayName = "Numbers are written as str(Decimal)")]
    [DataRow(new[] { "-c", "x", "-r" }, "x,n\ninfinity,a\n-inf,b\n7,c\n", "x,n\nInfinity,a\n7,c\n-Infinity,b\n", DisplayName = "Infinities sort past every finite number")]
    [DataRow(new[] { "-c", "s" }, "s,n\n\uFF21,a\n\U0001F600,b\nz,c\n", "s,n\nz,c\n\uFF21,a\n\U0001F600,b\n", DisplayName = "Strings sort by code point, so U+1F600 follows U+FF21")]
    [DataRow(new[] { "-c", "s", "-i" }, "s,n\nst,a\n\u00DF,b\nsr,c\n", "s,n\nsr,c\n\u00DF,b\nst,a\n", DisplayName = "-i upper-cases \u00DF to SS, as str.upper does")]
    [DataRow(new[] { "-c", "a,b" }, "a,b\n,2\n,1\n5,9\n", "a,b\n5,9\n,1\n,2\n", DisplayName = "Two nulls are equal (NullOrder.__eq__), so the next column decides")]
    [DataRow(new[] { "-y", "0" }, "a,b\nx\n", "a,b\nx,\n", DisplayName = "A short row is padded with nulls (__init__.py lines 130-131)")]
    [DataRow(new string[0], "a,b\n2,x\n\n1,y\n", "a,b\n1,y\n2,x\n,\n", DisplayName = "A blank line is a row of nulls, sorted last")]
    [DataRow(new[] { "-H" }, "2,x\n1,y\n", "a,b\n1,y\n2,x\n", DisplayName = "-H names the columns a, b and hides agate's warning (cli.py lines 142-144)")]
    [DataRow(new[] { "--no-header-row", "-c", "b", "-y", "0" }, "2,x\n1,y\n", "a,b\n2,x\n1,y\n", DisplayName = "--no-header-row with -c by letter name")]
    [DataRow(new[] { "-u", "2", "-c", "n" }, "\"n\",\"s\"\n10,\"a\"\n9.5,\"b\"\n", "n,s\n9.5,b\n10.0,a\n", DisplayName = "-u 2 reads unquoted fields as floats, which cast to Number by repr")]
    [DataRow(new[] { "-u", "2", "-c", "n" }, "\"n\",\"s\"\n10,\"a\"\n\"x\",\"b\"\n", "n,s\n10.0,a\nx,b\n", DisplayName = "-u 2: a column with a float and a non-number is Text")]
    [DataRow(new[] { "-c", "n" }, "n,s\n\"x\ry\",a\n", "n,s\n\"x\ny\",a\n", DisplayName = "A \\r in a value is written as \\n (agate Writer)")]
    public void Run_StandardInput_SortsAsCsvsortDoes(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(arguments, input);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-V" }, DisplayName = "-V")]
    [DataRow(new[] { "--version" }, DisplayName = "--version")]
    public void Run_Version_PrintsCsvsort220(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(arguments);

        Assert.AreEqual("csvsort 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_DescribesCsvsortsOwnOptions()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["--help"]);

        StringAssert.StartsWith(output, "usage: csvsort [-h]");
        StringAssert.Contains(output, "Sort CSV files. Like the Unix \"sort\" command, but for tabular data.");
        StringAssert.Contains(output, "-y, --snifflimit SNIFF_LIMIT");
        StringAssert.Contains(output, "-I, --no-inference");
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputIsTerminalAndNoFile_ErrorsWithExitCode2()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run([], standardInputIsTerminal: true);

        StringAssert.StartsWith(error, "usage: csvsort [-h]");
        StringAssert.EndsWith(error, "\ncsvsort: error: You must provide an input file or piped data.\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputIsTerminalWithNames_ListsTheNames()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-n"], "a,b\n", standardInputIsTerminal: true);

        Assert.AreEqual("  1: a\n  2: b\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-y", "x" }, "csvsort: error: argument -y/--snifflimit: invalid int value: 'x'\n", DisplayName = "-y takes an int")]
    [DataRow(new[] { "--bogus" }, "csvsort: error: unrecognized arguments: --bogus\n", DisplayName = "An unknown option")]
    public void Run_BadArgument_ErrorsWithExitCode2(string[] arguments, string lastLine)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(arguments);

        StringAssert.EndsWith(error, lastLine);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-c", "nope", "people.csv" }, "ColumnIdentifierError: Column 'nope' is invalid. It is neither an integer nor a column name. Column names are: 'name', 'age', 'joined'\n", DisplayName = "An unknown -c column")]
    [DataRow(new[] { "-n", "-H", "people.csv" }, "RequiredHeaderError: You cannot use --no-header-row with the -n or --names options.\n", DisplayName = "-n with -H")]
    [DataRow(new[] { "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file")]
    [DataRow(new[] { "-z", "3", "people.csv" }, "FieldSizeLimitError: CSV contains a field longer than the maximum length of 3 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n", DisplayName = "-z below a field's length")]
    [DataRow(new[] { "-L", "de_DE", "people.csv" }, "NotSupportedException: The number symbols of locale 'de_DE' are not ported yet (BL-208).\n", DisplayName = "A locale not ported yet")]
    public void Run_Exception_ReportsItWithExitCode1(string[] arguments, string expectedError)
    {
        (int exitCode, _, string error) = CsvsortRunner.Run(arguments);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("a,b\n7,2,3\n", "ValueError: Row 0 has 3 values, but Table only has 2 columns.\n", DisplayName = "A row longer than the header (__init__.py lines 126-129)")]
    [DataRow("x,y\nnan,a\n1,b\n", "InvalidOperation: [<class 'decimal.InvalidOperation'>]\n", DisplayName = "A NaN ordered against a number raises InvalidOperation")]
    [DataRow("x,y\n2020-01-01T00:00:00Z,a\n2020-01-01 10:00,b\n", "TypeError: can't compare offset-naive and offset-aware datetimes\n", DisplayName = "A naive and an aware date-time")]
    public void Run_UnorderableInput_ReportsItWithExitCode1(string input, string expectedError)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-y", "0", "-c", "1"], input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_NaNBesideNullsOnly_SortsWithoutError()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-c", "x"], "x,y\n,a\nnan,b\n");

        Assert.AreEqual("x,y\nNaN,b\n,a\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("a\n2\n1\n", "a\n1\n2\n", DisplayName = "One column has no delimiter to sniff")]
    [DataRow("", "\n", DisplayName = "Empty input")]
    public void Run_UnsniffableInput_WarnsAndReadsCommas(string input, string expected)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run([], input);

        Assert.AreEqual("agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n", error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_SkippedLinesOnStandardInput_SniffsNothingFromAShortInput()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-K", "1"], "#\na;b\n2;x\n1;y\n");

        StringAssert.StartsWith(error, "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n");
        Assert.AreEqual("a;b\n1;y\n2;x\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_SkippedLinesInAFile_SniffsWhatFollows()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-K", "1", "skip.csv", "-c", "v"]);

        Assert.AreEqual("n,v\na,1\nb,2\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("a,a,b\n7,2,3\n", "a,a_2,b\n7,2,3\n", "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\n", DisplayName = "A repeated name is renamed (utils.py lines 280-288)")]
    [DataRow("a,,c\n7,2,3\n", "a,b,c\n7,2,3\n", "agate/utils.py:272: UnnamedColumnWarning: Column 1 has no name. Using \"b\".\n  warn_unnamed_column(i, new_value)\n", DisplayName = "An empty name takes its letter (utils.py lines 270-272)")]
    [DataRow("\n7,2\n", "a,b\n7,2\n", "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a', 'b')\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", DisplayName = "An empty header row: letter names from the first row (__init__.py lines 81-91)")]
    [DataRow("\n7\n", "a\n7\n", "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a',)\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", DisplayName = "One letter name is a one-element tuple")]
    public void Run_HeaderNeedingNames_WarnsAsAgateDoes(string input, string expected, string expectedError)
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-y", "0"], input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_HeaderWithAFloatName_RaisesValueError()
    {
        (int exitCode, _, string error) = CsvsortRunner.Run(["-y", "0", "-u", "2"], "1,\"b\"\n2,\"x\"\n");

        Assert.AreEqual("ValueError: Column names must be strings or None.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_HeaderWithAZeroFloatName_TakesItsLetterName()
    {
        (int exitCode, string output, string error) = CsvsortRunner.Run(["-y", "0", "-u", "2"], "0,\"b\"\n2,\"x\"\n");

        StringAssert.Contains(error, "UnnamedColumnWarning: Column 0 has no name. Using \"a\".");
        Assert.AreEqual("a,b\n2.0,x\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_ProcessSurroundings_RunsWithoutAnEnvironment()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvsortTool.Run(["-V"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("csvsort 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }
}
