namespace Snip.Csvkit.Csvjoin.UnitTests;

/// <summary>
/// csvjoin's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvjoin.py</c> and <c>csvkit/cli.py</c>, and
/// agate 1.14.2's <c>agate/table/from_csv.py</c>, <c>join.py</c>, <c>to_csv.py</c>, <c>__init__.py</c> and
/// <c>utils.py</c>, since no csvkit binary runs in a lane. Line numbers cite csvjoin.py unless another file is named.
/// </summary>
[TestClass]
public sealed class CsvjoinToolTests
{
    private const string Usage = "usage: csvjoin ";

    [TestMethod]
    [DataRow(new[] { "a.csv" }, "id,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "One file is copied, typed (line 90, to_csv.py)")]
    [DataRow(new[] { "a.csv", "b.csv" }, "id,name,id2,age\n1,alice,1,30\n2,bob,2,40\n3,carol,4,50\n", DisplayName = "No -c: a sequential full outer join on row number (lines 113-116)")]
    [DataRow(new[] { "-c", "id", "a.csv", "b.csv" }, "id,name,age\n1,alice,30\n2,bob,40\n", DisplayName = "-c: an inner join without the right key (lines 109-112, join.py 129-131)")]
    [DataRow(new[] { "--columns", "1", "a.csv", "b.csv" }, "id,name,age\n1,alice,30\n2,bob,40\n", DisplayName = "--columns takes a 1-based column number (cli.py match_column_identifier)")]
    [DataRow(new[] { "--zero", "-c", "1", "a.csv", "b.csv" }, "id,name,age\n1,alice,30\n2,bob,40\n", DisplayName = "--zero does not change csvjoin's 1-based numbers (line 88 passes no offset)")]
    [DataRow(new[] { "-c", " id ", "a.csv", "b.csv" }, "id,name,age\n1,alice,30\n2,bob,40\n", DisplayName = "-c names are stripped (lines 120-124)")]
    [DataRow(new[] { "--left", "-c", "id", "a.csv", "b.csv" }, "id,name,age\n1,alice,30\n2,bob,40\n3,carol,\n", DisplayName = "--left keeps unmatched left rows (lines 92-95)")]
    [DataRow(new[] { "--right", "-c", "id", "a.csv", "b.csv" }, "id,age,name\n1,30,alice\n2,40,bob\n4,50,\n", DisplayName = "--right joins from the last table (lines 96-104)")]
    [DataRow(new[] { "--outer", "-c", "id", "a.csv", "b.csv" }, "id,name,id2,age\n1,alice,1,30\n2,bob,2,40\n3,carol,,\n,,4,50\n", DisplayName = "--outer keeps both keys and unmatched rows (lines 105-108, join.py 199-209)")]
    [DataRow(new[] { "-c", "id,key", "a.csv", "c.csv" }, "id,name,city\n1,alice,Paris\n3,carol,Rome\n", DisplayName = "-c gives one name per file (lines 54-62)")]
    [DataRow(new[] { "-c", "id,id,key", "a.csv", "b.csv", "c.csv" }, "id,name,age,city\n1,alice,30,Paris\n", DisplayName = "Three files join left to right on the first key (line 112)")]
    [DataRow(new[] { "--left", "-c", "id,id,key", "a.csv", "b.csv", "c.csv" }, "id,name,age,city\n1,alice,30,Paris\n2,bob,40,\n3,carol,,Rome\n", DisplayName = "--left over three files")]
    [DataRow(new[] { "--right", "-c", "id,id,key", "a.csv", "b.csv", "c.csv" }, "key,city,age,name\n1,Paris,30,alice\n3,Rome,,carol\n", DisplayName = "--right over three files joins right to left (lines 100-104)")]
    [DataRow(new[] { "--outer", "-c", "id,key", "a.csv", "c.csv" }, "id,name,key,city\n1,alice,1,Paris\n2,bob,,\n3,carol,3,Rome\n", DisplayName = "--outer with different key names")]
    [DataRow(new[] { "-c", "n", "keys.csv", "keys2.csv" }, "n,m\n1,x\n", DisplayName = "Number keys compare by value: 1 equals 1.0 (Decimal ==)")]
    [DataRow(new[] { "-c", "n", "-I", "keys.csv", "keys2.csv" }, "n,m\n", DisplayName = "-I: keys compare as text, so 1 is not 1.0")]
    [DataRow(new[] { "--no-inference", "types.csv" }, "n,b,d,dt,x\n1.50,TRUE,2020-01-02,2020-01-02 03:04:05,\n", DisplayName = "--no-inference writes text, nulls still empty (cli.py 362-363)")]
    [DataRow(new[] { "types.csv" }, "n,b,d,dt,x\n1.50,True,2020-01-02,2020-01-02T03:04:05,\n", DisplayName = "Inferred types are written by csvify (number.py, boolean str, date isoformat, date_time isoformat)")]
    [DataRow(new[] { "--blanks", "-I", "types.csv" }, "n,b,d,dt,x\n1.50,TRUE,2020-01-02,2020-01-02 03:04:05,na\n", DisplayName = "--blanks keeps na (cli.py 353-354)")]
    [DataRow(new[] { "a.csv", "--null-value", "alice" }, "id,name\n1,\n2,bob\n3,carol\n", DisplayName = "--null-value adds a null (cli.py 357-358)")]
    [DataRow(new[] { "--date-format", "%m/%d/%Y", "dates.csv" }, "d\n2020-01-02\n", DisplayName = "--date-format parses dates (cli.py 372)")]
    [DataRow(new[] { "--datetime-format", "%d.%m.%Y %H:%M", "datetimes.csv" }, "dt\n2020-01-02T03:04:00\n", DisplayName = "--datetime-format parses datetimes (cli.py 373)")]
    [DataRow(new[] { "zeroes.csv" }, "n,m\n7,9\n", DisplayName = "007 is a number without --no-leading-zeroes")]
    [DataRow(new[] { "--no-leading-zeroes", "-y", "0", "zeroes.csv" }, "n,m\n007,9\n", DisplayName = "--no-leading-zeroes: 007 is not a number, so it is text (number.py)")]
    [DataRow(new[] { "-L", "en_US", "grouped.csv" }, "n\n1234.5\n", DisplayName = "-L en_US reads group separators (number.py)")]
    [DataRow(new[] { "--locale", "en_US", "-y", "0", "grouped.csv" }, "n\n1234.5\n", DisplayName = "--locale")]
    [DataRow(new[] { "semicolon.csv" }, "a,b\n5,2\n", DisplayName = "The dialect is sniffed from 1024 characters (from_csv.py 77-83)")]
    [DataRow(new[] { "-y", "0", "semicolon.csv" }, "a;b\n5;2\n", DisplayName = "-y 0 disables sniffing (from_csv.py 82)")]
    [DataRow(new[] { "--snifflimit", "-1", "semicolon.csv" }, "a,b\n5,2\n", DisplayName = "--snifflimit -1 sniffs the whole file (line 71, from_csv.py 65-68)")]
    [DataRow(new[] { "-y", "-5", "semicolon.csv" }, "a;b\n5;2\n", DisplayName = "A negative -y other than -1 sniffs nothing")]
    [DataRow(new[] { "-y", "1", "semicolon.csv" }, "a;b\n5;2\n", DisplayName = "A one-character sample sniffs no delimiter")]
    [DataRow(new[] { "-d", ";", "-y", "0", "semicolon.csv" }, "a,b\n5,2\n", DisplayName = "-d sets the delimiter")]
    [DataRow(new[] { "--delimiter", ":", "semicolon.csv" }, "a;b\n5;2\n", DisplayName = "--delimiter wins over the sniffed dialect")]
    [DataRow(new[] { "-t", "tabs.tsv" }, "a,b\n5,2\n", DisplayName = "-t reads tabs")]
    [DataRow(new[] { "--tabs", "-y", "0", "tabs.tsv" }, "a,b\n5,2\n", DisplayName = "--tabs")]
    [DataRow(new[] { "-q", "'", "-y", "0", "quoted.csv" }, "a,b\n\"x,y\",5\n", DisplayName = "-q sets the quote character")]
    [DataRow(new[] { "--quotechar", "'", "quoted.csv" }, "a,b\n\"x,y\",5\n", DisplayName = "--quotechar")]
    [DataRow(new[] { "-u", "2", "-y", "0", "nonnumeric.csv" }, "a,b\n1.0,x\n", DisplayName = "-u 2 reads unquoted fields as floats, cast by repr (number.py)")]
    [DataRow(new[] { "--quoting", "3", "-y", "0", "qnone.csv" }, "a,b\n\"\"\"x\"\"\",5\n", DisplayName = "--quoting 3 reads quote characters as text")]
    [DataRow(new[] { "--quoting", "3", "qnone.csv" }, "a,b\n\"\"\"x\"\"\",5\n", DisplayName = "--quoting wins over the sniffed dialect")]
    [DataRow(new[] { "-b", "-p", "\\", "-y", "0", "escaped.csv" }, "a,b\n\"x\"\"y\",5\n", DisplayName = "-b with -p reads an escaped quote")]
    [DataRow(new[] { "--no-doublequote", "--escapechar", "\\", "-y", "0", "escaped.csv" }, "a,b\n\"x\"\"y\",5\n", DisplayName = "--no-doublequote with --escapechar")]
    [DataRow(new[] { "spaced.csv" }, "a, b\n5,2\n", DisplayName = "Without -S, csvkit's skipinitialspace=False beats the sniffed True")]
    [DataRow(new[] { "-S", "spaced.csv" }, "a,b\n5,2\n", DisplayName = "-S skips spaces after the delimiter")]
    [DataRow(new[] { "--skipinitialspace", "-y", "0", "spaced.csv" }, "a,b\n5,2\n", DisplayName = "--skipinitialspace")]
    [DataRow(new[] { "-e", "latin-1", "-y", "0", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "-e decodes the files")]
    [DataRow(new[] { "--encoding", "latin-1", "-y", "0", "latin1.csv" }, "a\n\u00E9\n", DisplayName = "--encoding")]
    [DataRow(new[] { "-z", "100", "a.csv" }, "id,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "-z within the limit")]
    [DataRow(new[] { "-H", "a.csv" }, "a,b\nid,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "-H: letter names, agate's warning ignored (cli.py 141-145)")]
    [DataRow(new[] { "--no-header-row", "-c", "a", "a.csv", "b.csv" }, "a,b,b2\nid,name,age\n1,alice,30\n2,bob,40\n", DisplayName = "--no-header-row joins on letter names")]
    [DataRow(new[] { "-K", "1", "skip.csv" }, "id,x\n5,z\n", DisplayName = "-K skips lines before the header (from_csv.py 56-61)")]
    [DataRow(new[] { "--skip-lines", "9", "a.csv" }, "\n", DisplayName = "--skip-lines past the end leaves an empty table")]
    [DataRow(new[] { "-l", "a.csv" }, "line_number,id,name\n1,1,alice\n2,2,bob\n3,3,carol\n", DisplayName = "-l numbers the rows (agate Writer)")]
    [DataRow(new[] { "--linenumbers", "-c", "id", "a.csv", "b.csv" }, "line_number,id,name,age\n1,1,alice,30\n2,2,bob,40\n", DisplayName = "--linenumbers")]
    [DataRow(new[] { "--add-bom", "a.csv" }, "\uFEFFid,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "--add-bom (cli.py 138-139)")]
    [DataRow(new[] { "-v", "a.csv" }, "id,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "-v changes nothing when nothing fails")]
    [DataRow(new[] { "--verbose", "a.csv" }, "id,name\n1,alice\n2,bob\n3,carol\n", DisplayName = "--verbose")]
    [DataRow(new[] { "-c", "", "a.csv", "b.csv" }, "id,name,id2,age\n1,alice,1,30\n2,bob,2,40\n3,carol,4,50\n", DisplayName = "An empty -c is no -c (line 54)")]
    [DataRow(new[] { "-c", "n", "nulls.csv", "nulls.csv" }, "n,m,m2\n,x,x\n", DisplayName = "None keys match (None == None)")]
    public void Run_Files_JoinsAsCsvjoinDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments, files: ExtraFiles());

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
        Assert.IsFalse(error.Contains("Error", StringComparison.Ordinal) && !error.Contains("Error sniffing", StringComparison.Ordinal), error);
    }

    [TestMethod]
    [DataRow(new[] { "a.csv" }, "", DisplayName = "A sniffed file warns nothing")]
    [DataRow(new[] { "one.csv" }, CsvjoinRunner.SniffWarning, DisplayName = "A failed sniff is agate's RuntimeWarning (csv_py3.py Sniffer.sniff)")]
    [DataRow(new[] { "one.csv", "one.csv" }, CsvjoinRunner.SniffWarning, DisplayName = "The same warning from the same line shows once (warnings' default action)")]
    [DataRow(new[] { "-y", "1", "semicolon.csv" }, CsvjoinRunner.SniffWarning, DisplayName = "A one-character sample fails to sniff")]
    [DataRow(new[] { "dup.csv" }, "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\nagate/utils.py:272: UnnamedColumnWarning: Column 2 has no name. Using \"c\".\n  warn_unnamed_column(i, new_value)\n", DisplayName = "Duplicate and empty names (utils.py deduplicate)")]
    [DataRow(new[] { "x.csv", "y.csv" }, "agate/utils.py:288: DuplicateColumnWarning: Column name \"x2\" already exists in Table. Column will be renamed to \"x2_2\".\n  warn_duplicate_column(new_value, final_value)\n", DisplayName = "A joined name that clashes is renamed by _fork")]
    [DataRow(new[] { "blankhead.csv" }, "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a', 'b')\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", DisplayName = "A blank header row gives letter names (table/__init__.py)")]
    [DataRow(new[] { "-y", "0", "blank1.csv" }, "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a',)\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", DisplayName = "A one-name tuple keeps its comma")]
    [DataRow(new[] { "-u", "5", "-y", "0", "nullhead.csv" }, "agate/utils.py:272: UnnamedColumnWarning: Column 1 has no name. Using \"b\".\n  warn_unnamed_column(i, new_value)\n", DisplayName = "A None name under -u 5 (QUOTE_NOTNULL) gets its letter name")]
    [DataRow(new[] { "-H", "a.csv" }, "", DisplayName = "-H ignores that warning")]
    public void Run_Files_WarnsAsPythonDoes(string[] arguments, string expectedError)
    {
        (int exitCode, _, string error) = CsvjoinRunner.Run(arguments, files: ExtraFiles());

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_DuplicateAndBlankHeaders_WritesTheirNewNames()
    {
        (_, string dupOutput, _) = CsvjoinRunner.Run(["dup.csv"]);
        (_, string blankOutput, _) = CsvjoinRunner.Run(["blankhead.csv"]);
        (_, string clashOutput, _) = CsvjoinRunner.Run(["x.csv", "y.csv"]);

        Assert.AreEqual("a,a_2,c\n4,2,3\n", dupOutput);
        Assert.AreEqual("a,b\n5,2\n", blankOutput);
        Assert.AreEqual("x,x2,x2_2,z\n5,2,3,4\n", clashOutput);
    }

    [TestMethod]
    [DataRow(new[] { "-y", "0", "long.csv" }, "ValueError: Row 0 has 2 values, but Table only has 1 columns.\n", DisplayName = "A row longer than the header (table/__init__.py)")]
    [DataRow(new[] { "-c", "zz", "a.csv", "b.csv" }, "ColumnIdentifierError: Column 'zz' is invalid. It is neither an integer nor a column name. Column names are: 'id', 'name'\n", DisplayName = "An unknown -c name (cli.py match_column_identifier)")]
    [DataRow(new[] { "-v", "-c", "zz", "a.csv", "b.csv" }, "csvkit.exceptions.ColumnIdentifierError: Column 'zz' is invalid. It is neither an integer nor a column name. Column names are: 'id', 'name'\n", DisplayName = "-v names the exception in full")]
    [DataRow(new[] { "-c", "3", "a.csv", "b.csv" }, "ColumnIdentifierError: Column 3 is invalid. The last column is 'name' at index 2.\n", DisplayName = "A -c number past the last column")]
    [DataRow(new[] { "-c", "1", "empty.csv" }, CsvjoinRunner.SniffWarning + "IndexError: tuple index out of range\n", DisplayName = "-c on an empty table (column_names is a tuple)")]
    [DataRow(new[] { "missing.csv" }, "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file fails when read (LazyFile)")]
    [DataRow(new[] { "-e", "bogus", "a.csv" }, "LookupError: unknown encoding: bogus\n", DisplayName = "An unknown encoding fails when the file is read")]
    [DataRow(new[] { "-e", "bogus", "-" }, "LookupError: unknown encoding: bogus\n", DisplayName = "An unknown encoding fails when standard input is reconfigured (cli.py 276)")]
    [DataRow(new[] { "-u", "2", "-y", "0", "numberhead.csv" }, "ValueError: Column names must be strings or None.\n", DisplayName = "A number in the header under -u 2 (utils.py deduplicate)")]
    [DataRow(new[] { "-y", "100000000000000000000", "a.csv" }, "OverflowError: Python int too large to convert to C ssize_t\n", DisplayName = "A -y past C's ssize_t")]
    [DataRow(new[] { "-H", "-y", "0", "blankhead.csv" }, "ValueError: Row 1 has 2 values, but Table only has 0 columns.\n", DisplayName = "-H: a blank first row gives no columns (table/__init__.py)")]
    public void Run_Failure_ReportsTheExceptionWithExitCodeOne(string[] arguments, string expectedError)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments, files: ExtraFiles());

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FieldOverTheLimit_ReportsAgatesFieldSizeLimitError()
    {
        (int exitCode, _, string error) = CsvjoinRunner.Run(["-z", "3", "a.csv"]);

        StringAssert.EndsWith(error, ": CSV contains a field longer than the maximum length of 3 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n");
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_UnknownLocale_ReportsItWithExitCodeOne()
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(["-L", "bogus", "a.csv"]);

        StringAssert.Contains(error, "'bogus'");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_SecondNumberHeaderZero_GivesItsLetterName()
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(["-u", "2", "-y", "0", "zerohead.csv"], files: ExtraFiles());

        Assert.AreEqual("a,b\n1.0,x\n", output);
        Assert.AreEqual("agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-c", "a,b", "a.csv", "b.csv", "c.csv" }, CsvjoinArguments.ColumnCountError, DisplayName = "-c names neither one nor one per file (lines 60-62)")]
    [DataRow(new[] { "--outer", "a.csv", "b.csv" }, CsvjoinArguments.OuterJoinWithoutColumnsError, DisplayName = "--outer without -c (lines 64-65)")]
    [DataRow(new[] { "--left", "a.csv", "b.csv" }, CsvjoinArguments.OuterJoinWithoutColumnsError, DisplayName = "--left without -c")]
    [DataRow(new[] { "--right", "-c", "", "a.csv" }, CsvjoinArguments.OuterJoinWithoutColumnsError, DisplayName = "--right with an empty -c")]
    [DataRow(new[] { "--left", "--right", "-c", "id", "a.csv", "b.csv" }, CsvjoinArguments.LeftAndRightError, DisplayName = "--left with --right (lines 67-68)")]
    [DataRow(new[] { "--left", "-e", "bogus", "missing.csv", "b.csv" }, CsvjoinArguments.OuterJoinWithoutColumnsError, DisplayName = "Argument errors come before any file is read")]
    public void Run_ArgumentError_WritesUsageAndExitsTwo(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments);

        StringAssert.StartsWith(error, Usage);
        StringAssert.EndsWith(error, $"\ncsvjoin: error: {message}\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], DisplayName = "No FILE")]
    [DataRow(new[] { "-" }, DisplayName = "FILE -")]
    public void Run_TerminalAndNoFile_AsksForInput(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments, standardInputIsTerminal: true);

        StringAssert.StartsWith(error, Usage);
        StringAssert.EndsWith(error, $"\ncsvjoin: error: {CsvjoinArguments.NoInputError}\n");
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalWithAFile_ReadsTheFile()
    {
        (int exitCode, string output, _) = CsvjoinRunner.Run(["a.csv"], standardInputIsTerminal: true);

        Assert.AreEqual("id,name\n1,alice\n2,bob\n3,carol\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--add-bom", "-" }, "\uFEFF", DisplayName = "--add-bom is written before main's check (cli.py 138-139)")]
    [DataRow(new[] { "-" }, "", DisplayName = "No byte-order mark without --add-bom")]
    public void Run_TerminalAndNoFile_WritesTheByteOrderMarkFirst(string[] arguments, string expectedOutput)
    {
        (int exitCode, string output, _) = CsvjoinRunner.Run(arguments, standardInputIsTerminal: true);

        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-V" }, DisplayName = "-V")]
    [DataRow(new[] { "--version" }, DisplayName = "--version")]
    public void Run_Version_PrintsCsvjoin220(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments);

        Assert.AreEqual("csvjoin 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_PrintsUsageDescriptionAndEpilog()
    {
        (int exitCode, string output, _) = CsvjoinRunner.Run(["--help"]);

        StringAssert.StartsWith(output, Usage);
        StringAssert.Contains(output, CsvjoinArguments.Description);
        StringAssert.Contains(output, "Note that the join operation requires reading all files into memory. Don't try");
        StringAssert.Contains(output, "--outer");
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_UnknownOption_IsAnArgparseError()
    {
        (int exitCode, _, string error) = CsvjoinRunner.Run(["-y", "x", "a.csv"]);

        StringAssert.EndsWith(error, "csvjoin: error: argument -y/--snifflimit: invalid int value: 'x'\n");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], "a,b\n5,2\n", "a,b\n5,2\n", "", DisplayName = "No FILE reads standard input (default ['-'])")]
    [DataRow(new[] { "-c", "id", "-", "b.csv" }, "id,x\n4,z\n", "id,x,age\n4,z,50\n", "", DisplayName = "Standard input joins with a file")]
    [DataRow(new[] { "", "-y", "0" }, "a\n5\n", "a\n5\n", "", DisplayName = "An empty path is standard input")]
    [DataRow(new[] { "-K", "1" }, "skip\na,b\n5,2\n", "a,b\n5,2\n", CsvjoinRunner.SniffWarning, DisplayName = "-K on short standard input leaves peek an empty sample (from_csv.py 70-76)")]
    [DataRow(new[] { "-y", "-1", "-" }, "a;b\n5;2\n", "a,b\n5,2\n", "", DisplayName = "-y -1 on standard input reads it all as the sample")]
    [DataRow(new[] { "-" }, "a\n\"x\ry\"\n", "a\n\"x\ny\"\n", CsvjoinRunner.SniffWarning, DisplayName = "A \\r in a value is written as \\n (agate Writer)")]
    [DataRow(new[] { "-y", "0", "-" }, "a,b\n5\n", "a,b\n5,\n", "", DisplayName = "A short row is padded with None")]
    [DataRow(new[] { "-y", "0", "-" }, "a\nna\n2\n", "a\n\"\"\n2\n", "", DisplayName = "A lone null is written as \"\" (CPython writer)")]
    public void Run_StandardInput_ReadsItOnce(string[] arguments, string standardInput, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments, standardInput);

        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-", "-" }, "ValueError: peek of closed file\n", DisplayName = "A second - is closed: peek fails (bufferedio.c)")]
    [DataRow(new[] { "-y", "0", "-", "-" }, "ValueError: I/O operation on closed file.\n", DisplayName = "-y 0: csv.reader fails on the closed file")]
    [DataRow(new[] { "-y", "-1", "-", "-" }, "ValueError: I/O operation on closed file.\n", DisplayName = "-y -1: read fails on the closed file")]
    [DataRow(new[] { "-K", "1", "-", "-" }, "ValueError: I/O operation on closed file.\n", DisplayName = "-K: readline fails on the closed file")]
    public void Run_StandardInputTwice_FailsOnTheClosedStream(string[] arguments, string expectedError)
    {
        (int exitCode, string output, string error) = CsvjoinRunner.Run(arguments, "a,b\n1,2\n");

        Assert.AreEqual(string.Empty, output);
        StringAssert.EndsWith(error, expectedError);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_DefaultEntryPoint_RunsInTheProcess()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvjoinTool.Run(["--version"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("csvjoin 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }

    private static Dictionary<string, string> ExtraFiles() => new()
    {
        ["keys.csv"] = "n\n1\n2\n",
        ["keys2.csv"] = "n,m\n1.0,x\n3,y\n",
        ["dates.csv"] = "d\n01/02/2020\n",
        ["datetimes.csv"] = "dt\n02.01.2020 03:04\n",
        ["zeroes.csv"] = "n,m\n007,9\n",
        ["grouped.csv"] = "n\n\"1,234.5\"\n",
        ["tabs.tsv"] = "a\tb\n5\t2\n",
        ["quoted.csv"] = "a,b\n'x,y',5\n",
        ["nonnumeric.csv"] = "\"a\",\"b\"\n1,\"x\"\n",
        ["numberhead.csv"] = "1,\"b\"\n2,\"x\"\n",
        ["zerohead.csv"] = "0,\"b\"\n1,\"x\"\n",
        ["escaped.csv"] = "a,b\n\"x\\\"y\",5\n",
        ["qnone.csv"] = "a,b\n\"x\",5\n",
        ["blank1.csv"] = "\n5\n",
        ["nullhead.csv"] = "a,\n5,2\n",
        ["spaced.csv"] = "a, b\n5, 2\n",
        ["nulls.csv"] = "n,m\n,x\n",
    };
}
