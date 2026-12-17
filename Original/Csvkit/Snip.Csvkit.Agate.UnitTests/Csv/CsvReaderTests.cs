using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>
/// Pins CPython 3.14's <c>csv.reader</c> as <c>Modules/_csv.c</c> (<c>parse_process_char</c>,
/// <c>parse_save_field</c>, <c>Reader_iternext</c>) reads; no Python binary exists to measure (ADR-0066).
/// </summary>
[TestClass]
public sealed class CsvReaderTests
{
    [TestMethod]
    public void ReadRow_QuoteMinimal_ReadsQuotedDelimitersAndDoubledQuotes()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a,\"b,c\",\"x\"\"y\"\r\n", new CsvDialectOptions());

        Assert.HasCount(1, rows);
        CollectionAssert.AreEqual(new object?[] { "a", "b,c", "x\"y" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_BlankLines_ReadAsEmptyRecords()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a\n\nb\n\r\n", new CsvDialectOptions());

        Assert.HasCount(4, rows);
        Assert.IsEmpty(rows[1]);
        Assert.IsEmpty(rows[3]);
        CollectionAssert.AreEqual(new object?[] { "b" }, rows[2].ToArray());
    }

    [TestMethod]
    public void ReadRow_QuoteAll_ReadsLikeQuoteMinimal()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"1\",2\n", new CsvDialectOptions { Quoting = CsvQuoting.All });

        CollectionAssert.AreEqual(new object?[] { "1", "2" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_QuoteNonNumeric_ReadsUnquotedFieldsAsFloatsAndEmptyAsText()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\",1.5,\n", new CsvDialectOptions { Quoting = CsvQuoting.NonNumeric });

        CollectionAssert.AreEqual(new object?[] { "a", 1.5, string.Empty }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_QuoteNonNumericAndUnquotedText_RaisesValueError()
    {
        CsvReader reader = Reader("abc\n", new CsvDialectOptions { Quoting = CsvQuoting.NonNumeric });

        PythonException error = Assert.ThrowsExactly<PythonException>(() => reader.ReadRow());

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("could not convert string to float: 'abc'", error.Message);
    }

    [TestMethod]
    public void ReadRow_QuoteNone_KeepsQuoteCharactersAsText()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\",b\n", new CsvDialectOptions { Quoting = CsvQuoting.None });

        CollectionAssert.AreEqual(new object?[] { "\"a\"", "b" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_QuoteStrings_ReadsFloatsAndEmptyUnquotedAsNone()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\",1,,\"\"\n", new CsvDialectOptions { Quoting = CsvQuoting.Strings });

        CollectionAssert.AreEqual(new object?[] { "a", 1.0, null, string.Empty }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_QuoteNotNull_ReadsEmptyUnquotedAsNone()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"\",,x\n", new CsvDialectOptions { Quoting = CsvQuoting.NotNull });

        CollectionAssert.AreEqual(new object?[] { string.Empty, null, "x" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_EscapedQuoteWithoutDoubleQuote_ReadsQuote()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\\\"b\"\n", new CsvDialectOptions { DoubleQuote = false, EscapeChar = "\\" });

        CollectionAssert.AreEqual(new object?[] { "a\"b" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_DoubledQuoteWithoutDoubleQuote_EndsQuotedPartAndKeepsTheRest()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\"\"b\"\n", new CsvDialectOptions { DoubleQuote = false });

        CollectionAssert.AreEqual(new object?[] { "a\"b\"" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_EscapeCharInUnquotedFields_EscapesDelimiters()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a\\,b,\\,c\n", new CsvDialectOptions { EscapeChar = "\\" });

        CollectionAssert.AreEqual(new object?[] { "a,b", ",c" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_EscapedNewline_ContinuesFieldOnNextLine()
    {
        CsvReader reader = Reader("a\\\nb\n", new CsvDialectOptions { EscapeChar = "\\" });

        IReadOnlyList<object?>? row = reader.ReadRow();

        CollectionAssert.AreEqual(new object?[] { "a\nb" }, row!.ToArray());
        Assert.AreEqual(2, reader.LineNumber);
    }

    [TestMethod]
    public void ReadRow_EscapedCarriageReturnMidLine_KeepsIt()
    {
        CsvReader reader = new(["a\\\rb\n"], CsvDialect.Create(new CsvDialectOptions { EscapeChar = "\\" }));

        IReadOnlyList<object?>? row = reader.ReadRow();

        CollectionAssert.AreEqual(new object?[] { "a\rb" }, row!.ToArray());
    }

    [TestMethod]
    public void ReadRow_EscapeAtEndOfInput_ReadsNewline()
    {
        CsvReader reader = new(["a\\"], CsvDialect.Create(new CsvDialectOptions { EscapeChar = "\\" }));

        IReadOnlyList<object?>? row = reader.ReadRow();

        CollectionAssert.AreEqual(new object?[] { "a\n" }, row!.ToArray());
        Assert.IsNull(reader.ReadRow());
    }

    [TestMethod]
    public void ReadRow_EscapeAtEndOfLineInQuotedField_ReadsNewline()
    {
        CsvReader reader = new(["\"a\\", "b\"\n"], CsvDialect.Create(new CsvDialectOptions { EscapeChar = "\\" }));

        IReadOnlyList<object?>? row = reader.ReadRow();

        CollectionAssert.AreEqual(new object?[] { "a\nb" }, row!.ToArray());
    }

    [TestMethod]
    public void ReadRow_QuotedFieldAcrossLines_KeepsTheLineBreak()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\r\nb\",c\n", new CsvDialectOptions());

        CollectionAssert.AreEqual(new object?[] { "a\r\nb", "c" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_SkipInitialSpace_SkipsSpacesAfterDelimiters()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a, b,  \"c\"\n", new CsvDialectOptions { SkipInitialSpace = true });

        CollectionAssert.AreEqual(new object?[] { "a", "b", "c" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_NoSkipInitialSpace_KeepsSpaces()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a, b\n", new CsvDialectOptions());

        CollectionAssert.AreEqual(new object?[] { "a", " b" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_TrailingDelimiter_ReadsEmptyLastField()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a,\nb,", new CsvDialectOptions());

        CollectionAssert.AreEqual(new object?[] { "a", string.Empty }, rows[0].ToArray());
        CollectionAssert.AreEqual(new object?[] { "b", string.Empty }, rows[1].ToArray());
    }

    [TestMethod]
    public void ReadRow_TextAfterClosingQuote_KeepsItWhenNotStrict()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"a\"b,c\n", new CsvDialectOptions());

        CollectionAssert.AreEqual(new object?[] { "ab", "c" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_TextAfterClosingQuoteWhenStrict_RaisesDelimiterExpected()
    {
        CsvReader reader = Reader("\"a\"b\n", new CsvDialectOptions { Strict = true });

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("',' expected after '\"'", error.Message);
        Assert.AreEqual("_csv.Error", error.TypeName);
    }

    [TestMethod]
    public void ReadRow_UnclosedQuoteAtEndOfInput_ReadsFieldWhenNotStrict()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("\"abc\n", new CsvDialectOptions());

        CollectionAssert.AreEqual(new object?[] { "abc\n" }, rows[0].ToArray());
    }

    [TestMethod]
    public void ReadRow_UnclosedQuoteAtEndOfInputWhenStrict_RaisesUnexpectedEnd()
    {
        CsvReader reader = Reader("\"abc", new CsvDialectOptions { Strict = true });

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("unexpected end of data", error.Message);
    }

    [TestMethod]
    public void ReadRow_CarriageReturnInsideUnquotedLine_RaisesNewlineError()
    {
        CsvReader reader = new(["a\rb\n"], CsvDialect.Create(new CsvDialectOptions()));

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("new-line character seen in unquoted field - do you need to open the file with newline=''?", error.Message);
    }

    [TestMethod]
    public void ReadRow_FieldOverTheLimit_RaisesFieldLimitError()
    {
        CsvReader reader = new(["abcd\n"], CsvDialect.Create(new CsvDialectOptions()), fieldSizeLimit: 3);

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("field larger than field limit (3)", error.Message);
    }

    [TestMethod]
    public void ReadRow_FieldOverTheDefaultLimit_NamesTheDefaultLimit()
    {
        CsvReader reader = new([new string('a', 131073)], CsvDialect.Create(new CsvDialectOptions()));

        CsvException error = Assert.ThrowsExactly<CsvException>(() => reader.ReadRow());

        Assert.AreEqual("field larger than field limit (131072)", error.Message);
    }

    [TestMethod]
    public void ReadRow_FieldAtTheLimitCountedInCodePoints_Reads()
    {
        CsvReader reader = new(["😀,b\n"], CsvDialect.Create(new CsvDialectOptions()), fieldSizeLimit: 1);

        IReadOnlyList<object?>? row = reader.ReadRow();

        CollectionAssert.AreEqual(new object?[] { "😀", "b" }, row!.ToArray());
    }

    [TestMethod]
    public void ReadRow_AstralDelimiter_SplitsOnIt()
    {
        List<IReadOnlyList<object?>> rows = ReadAll("a😀b\n", new CsvDialectOptions { Delimiter = "😀" });

        CollectionAssert.AreEqual(new object?[] { "a", "b" }, rows[0].ToArray());
    }

    [TestMethod]
    public void Dialect_AfterCreate_IsTheGivenDialect()
    {
        CsvDialect dialect = CsvDialect.Create(new CsvDialectOptions());

        CsvReader reader = new([], dialect);

        Assert.AreSame(dialect, reader.Dialect);
        Assert.IsNull(reader.ReadRow());
        Assert.AreEqual(0, reader.LineNumber);
    }

    [TestMethod]
    public void ReadRow_EmptyLineText_ReadsEmptyRecord()
    {
        CsvReader reader = new([string.Empty], CsvDialect.Create(new CsvDialectOptions()));

        IReadOnlyList<object?>? row = reader.ReadRow();

        Assert.IsNotNull(row);
        Assert.IsEmpty(row);
    }

    private static CsvReader Reader(string text, CsvDialectOptions options) =>
        new(PythonTextLines.SplitKeepingLineEnds(text), CsvDialect.Create(options));

    private static List<IReadOnlyList<object?>> ReadAll(string text, CsvDialectOptions options)
    {
        CsvReader reader = Reader(text, options);
        List<IReadOnlyList<object?>> rows = [];
        for (IReadOnlyList<object?>? row = reader.ReadRow(); row is not null; row = reader.ReadRow())
        {
            rows.Add(row);
        }

        return rows;
    }
}
