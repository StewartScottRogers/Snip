namespace Snip.Csvkit.Csvformat.UnitTests;

/// <summary>
/// csvformat <c>-U 2</c>, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvformat.py</c> (<c>main</c>) and
/// <c>csvkit/cli.py</c> (<c>get_column_types</c>), its <c>tests/test_utilities/test_csvformat.py</c>
/// (<c>TestCSVFormatQuoteNonNumeric</c>), agate 1.14.2's <c>Table</c> and CPython 3.14's <c>Modules/_csv.c</c>,
/// since no csvkit binary runs in a lane (ADR-0066).
/// </summary>
[TestClass]
public sealed class CsvformatNonNumericTableTests
{
    /// <summary>A number column, a text column holding a null value and an empty field, and a number column with an empty field.</summary>
    private const string MixedRows = "1,Ann,9.50\n2,NA,\n3,,7\n";

    private const string MixedRowsWritten = "1,\"Ann\",9.50\n2,\"\",\"\"\n3,\"\",7\n";

    [TestMethod]
    public void NumbersAreUnquotedAndTextNullsAndEmptyFieldsAreQuoted()
    {
        // Decimal is written as str(Decimal), so 9.50 keeps its zero; None is not a number, so it is quoted.
        AssertWrites("\"id\",\"name\",\"score\"\n" + MixedRowsWritten, ["-U", "2"], "id,name,score\n" + MixedRows);
    }

    [TestMethod]
    public void SkipHeaderLeavesOutTheColumnNames()
    {
        AssertWrites(MixedRowsWritten, ["-U", "2", "-E"], "id,name,score\n" + MixedRows);
    }

    [TestMethod]
    public void NoHeaderRowWritesLetterNamesWithoutAWarning()
    {
        // cli.py run() ignores agate's "Column names not specified" warning under -H.
        AssertWrites("\"a\",\"b\",\"c\"\n" + MixedRowsWritten, ["-U", "2", "-H"], MixedRows);
    }

    [TestMethod]
    public void NoHeaderRowWithSkipHeaderWritesOnlyTheRows()
    {
        AssertWrites(MixedRowsWritten, ["-U", "2", "-H", "-E"], MixedRows);
    }

    [TestMethod]
    public void SkipLinesDropsLinesBeforeTheHeader()
    {
        AssertWrites("\"id\",\"name\",\"score\"\n" + MixedRowsWritten, ["-U", "2", "-K", "2"], "# one\n# two\nid,name,score\n" + MixedRows);
    }

    [TestMethod]
    public void AColumnWithOneValueThatIsNotANumberIsAllText()
    {
        AssertWrites("\"a\"\n\"1\"\n\"x\"\n", ["-U", "2"], "a\n1\nx\n");
    }

    [TestMethod]
    public void BooleansAndDatesAreText()
    {
        // get_column_types tests only Number and Text for --out-quoting 2.
        AssertWrites("\"a\",\"b\"\n\"True\",\"2020-01-01\"\n", ["-U", "2"], "a,b\nTrue,2020-01-01\n");
    }

    [TestMethod]
    public void TheDialectIsNotSniffed()
    {
        // from_csv's sniff_limit defaults to 0.
        AssertWrites("\"a;b\"\n\"1;2\"\n", ["-U", "2"], "a;b\n1;2\n");
    }

    [TestMethod]
    public void LocaleReadsNumbersWithItsSymbols()
    {
        // test_locale, over csvkit's examples/test_locale.csv.
        AssertWrites("\"a\",\"b\",\"c\"\n1.7,200000000,\"\"\n", ["-U", "2", "--locale", "de_DE"], "a,b,c\n\"1,7\",\"200.000.000\",\n");
    }

    [TestMethod]
    public void LineNumbersPutsAnUnquotedNumberFirst()
    {
        // test_linenumbers.
        AssertWrites("\"line_number\",\"a\",\"b\",\"c\"\n1,1,2,3\n", ["-U", "2", "--linenumbers"], "a,b,c\n1,2,3\n");
    }

    [TestMethod]
    public void OutQuotecharQuotesTheTextFields()
    {
        // test_quotechar.
        AssertWrites("#a#,#b#,#c#\n#1##2#,3,4\n", ["-U", "2", "-Q", "#"], "a,b,c\n1#2,3,4\n");
    }

    [TestMethod]
    public void OutEscapecharWithoutDoublequoteEscapesTheQuotes()
    {
        // test_doublequote.
        AssertWrites("\"a\"\n\"a #\"quoted#\" string\"\n", ["-U", "2", "-P", "#", "-B"], "a\n\"a \"\"quoted\"\" string\"");
    }

    [TestMethod]
    public void AFileOperandIsReadThroughTheTable()
    {
        AssertWrites("\"a\"|\"b\"|\"c\"\n1|\"x,y\"|3\n4|\"say \"\"hi\"\"\"|6\n", ["-U", "2", "-D", "|", "data.csv"], string.Empty);
    }

    [TestMethod]
    public void AShortRowIsPaddedWithNulls()
    {
        AssertWrites("\"a\",\"b\"\n1,2\n3,\"\"\n", ["-U", "2"], "a,b\n1,2\n3\n");
    }

    [TestMethod]
    public void AnEmptyInputWritesAnEmptyRowOfColumnNames()
    {
        // from_csv catches StopIteration (column_names = []), and writerow(()) writes the line terminator alone.
        AssertWrites("\n", ["-U", "2"], string.Empty);
    }

    [TestMethod]
    public void DuplicateAndEmptyColumnNamesAreRenamedWithAgatesWarnings()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-U", "2"], "a,a,\n1,2,3\n");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("\"a\",\"a_2\",\"c\"\n1,2,3\n", output);
        Assert.AreEqual(
            "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\n"
            + "agate/utils.py:272: UnnamedColumnWarning: Column 2 has no name. Using \"c\".\n  warn_unnamed_column(i, new_value)\n",
            error);
    }

    [TestMethod]
    public void ALongRowEndsWithAgatesValueErrorAndWritesNothing()
    {
        // The table is built before the header is written.
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-U", "2"], "a,b\n1,2\n3,4,5\n");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("ValueError: Row 1 has 3 values, but Table only has 2 columns.\n", error);
    }

    [TestMethod]
    public void AMissingFileEndsWithFileNotFoundError()
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(["-U", "2", "missing.csv"]);

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", error);
    }

    private static void AssertWrites(string expected, string[] arguments, string standardInput)
    {
        (int exitCode, string output, string error) = CsvformatRunner.Run(arguments, standardInput);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }
}
