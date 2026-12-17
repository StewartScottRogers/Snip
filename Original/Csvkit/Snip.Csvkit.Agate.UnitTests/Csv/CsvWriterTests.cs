using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>
/// Pins CPython 3.14's <c>csv.writer</c> as <c>Modules/_csv.c</c> (<c>csv_writerow</c>,
/// <c>join_append</c>, <c>join_append_data</c>) writes; no Python binary exists to measure (ADR-0066).
/// </summary>
[TestClass]
public sealed class CsvWriterTests
{
    [TestMethod]
    public void WriteRow_QuoteMinimal_QuotesOnlySpecialFieldsAndEndsWithCarriageReturnNewline()
    {
        string written = Write(new CsvDialectOptions(), ["a", "b,c", "d\"e", "f\ng", "h\ri", null, 1, 1.5, true]);

        Assert.AreEqual("a,\"b,c\",\"d\"\"e\",\"f\ng\",\"h\ri\",,1,1.5,True\r\n", written);
    }

    [TestMethod]
    public void WriteRow_QuoteAll_QuotesEveryField()
    {
        string written = Write(new CsvDialectOptions { Quoting = CsvQuoting.All }, ["a", 1, null]);

        Assert.AreEqual("\"a\",\"1\",\"\"\r\n", written);
    }

    [TestMethod]
    public void WriteRow_QuoteNonNumeric_QuotesEverythingButNumbers()
    {
        string written = Write(new CsvDialectOptions { Quoting = CsvQuoting.NonNumeric }, ["a", 1, null, 2.0, 10m]);

        Assert.AreEqual("\"a\",1,\"\",2.0,10\r\n", written);
    }

    [TestMethod]
    public void WriteRow_QuoteNoneWithEscapeChar_EscapesSpecialCharacters()
    {
        string written = Write(new CsvDialectOptions { Quoting = CsvQuoting.None, EscapeChar = "\\" }, ["a,b", "c\"d", "e\\f"]);

        Assert.AreEqual("a\\,b,c\\\"d,e\\\\f\r\n", written);
    }

    [TestMethod]
    public void WriteRow_QuoteNoneWithoutEscapeChar_RaisesNeedToEscape()
    {
        CsvException error = Assert.ThrowsExactly<CsvException>(() => Write(new CsvDialectOptions { Quoting = CsvQuoting.None }, ["a,b"]));

        Assert.AreEqual("need to escape, but no escapechar set", error.Message);
    }

    [TestMethod]
    public void WriteRow_QuoteStrings_QuotesOnlyStrings()
    {
        string written = Write(new CsvDialectOptions { Quoting = CsvQuoting.Strings }, ["a", 1, null]);

        Assert.AreEqual("\"a\",1,\r\n", written);
    }

    [TestMethod]
    public void WriteRow_QuoteNotNull_QuotesEverythingButNone()
    {
        string written = Write(new CsvDialectOptions { Quoting = CsvQuoting.NotNull }, ["a", 1, null]);

        Assert.AreEqual("\"a\",\"1\",\r\n", written);
    }

    [TestMethod]
    public void WriteRow_NoDoubleQuoteWithEscapeChar_EscapesQuoteWithoutQuotingField()
    {
        string written = Write(new CsvDialectOptions { DoubleQuote = false, EscapeChar = "\\" }, ["a\"b", "c\\d"]);

        Assert.AreEqual("a\\\"b,c\\\\d\r\n", written);
    }

    [TestMethod]
    public void WriteRow_NoDoubleQuoteWithoutEscapeChar_RaisesNeedToEscape()
    {
        CsvException error = Assert.ThrowsExactly<CsvException>(() => Write(new CsvDialectOptions { DoubleQuote = false }, ["a\"b"]));

        Assert.AreEqual("need to escape, but no escapechar set", error.Message);
    }

    [TestMethod]
    public void WriteRow_FieldHoldingLineTerminatorCharacter_QuotesIt()
    {
        string written = Write(new CsvDialectOptions { LineTerminator = "!" }, ["a!b", "c"]);

        Assert.AreEqual("\"a!b\",c!", written);
    }

    [TestMethod]
    public void WriteRow_SingleEmptyField_QuotesIt()
    {
        Assert.AreEqual("\"\"\r\n", Write(new CsvDialectOptions(), [string.Empty]));
        Assert.AreEqual("\"\"\r\n", Write(new CsvDialectOptions(), [null]));
        Assert.AreEqual("\"\"\r\n", Write(new CsvDialectOptions { Quoting = CsvQuoting.NotNull }, [string.Empty]));
    }

    [TestMethod]
    public void WriteRow_SingleEmptyFieldUnquotable_RaisesMustBeQuoted()
    {
        CsvException none = Assert.ThrowsExactly<CsvException>(() =>
            Write(new CsvDialectOptions { Quoting = CsvQuoting.None }, [string.Empty]));
        CsvException notNull = Assert.ThrowsExactly<CsvException>(() =>
            Write(new CsvDialectOptions { Quoting = CsvQuoting.NotNull }, [null]));
        CsvException strings = Assert.ThrowsExactly<CsvException>(() =>
            Write(new CsvDialectOptions { Quoting = CsvQuoting.Strings }, [null]));

        Assert.AreEqual("single empty field record must be quoted", none.Message);
        Assert.AreEqual(none.Message, notNull.Message);
        Assert.AreEqual(none.Message, strings.Message);
    }

    [TestMethod]
    public void WriteRow_NoFields_WritesLineTerminatorOnly()
    {
        Assert.AreEqual("\r\n", Write(new CsvDialectOptions(), []));
    }

    [TestMethod]
    public void WriteRow_EmptyFieldWithSpaceDelimiterAndSkipInitialSpace_QuotesIt()
    {
        string written = Write(new CsvDialectOptions { Delimiter = " ", SkipInitialSpace = true }, [string.Empty, "a", null]);

        Assert.AreEqual("\"\" a \"\"\r\n", written);
    }

    [TestMethod]
    public void WriteRow_EmptyFieldWithSpaceDelimiterAndSkipInitialSpaceUnquotable_RaisesMustBeQuoted()
    {
        CsvDialectOptions space = new() { Delimiter = " ", SkipInitialSpace = true };

        CsvException none = Assert.ThrowsExactly<CsvException>(() =>
            Write(space with { Quoting = CsvQuoting.None, EscapeChar = "\\" }, ["a", string.Empty]));
        CsvException notNull = Assert.ThrowsExactly<CsvException>(() =>
            Write(space with { Quoting = CsvQuoting.NotNull }, ["a", null]));
        string strings = Write(space with { Quoting = CsvQuoting.Strings }, ["a", string.Empty]);

        Assert.AreEqual("empty field must be quoted if delimiter is a space and skipinitialspace is true", none.Message);
        Assert.AreEqual(none.Message, notNull.Message);
        Assert.AreEqual("\"a\" \"\"\r\n", strings);
    }

    [TestMethod]
    public void WriteRow_AstralDelimiter_WritesIt()
    {
        Assert.AreEqual("a😀b\r\n", Write(new CsvDialectOptions { Delimiter = "😀" }, ["a", "b"]));
    }

    [TestMethod]
    public void WriteRows_TwoRows_WritesEachInTurn()
    {
        using StringWriter output = new();
        CsvWriter writer = new(output, CsvDialect.Create(new CsvDialectOptions()));

        writer.WriteRows([["a", "b"], ["c"]]);

        Assert.AreEqual("a,b\r\nc\r\n", output.ToString());
        Assert.AreEqual(',', writer.Dialect.Delimiter);
    }

    private static string Write(CsvDialectOptions options, object?[] row)
    {
        using StringWriter output = new();
        new CsvWriter(output, CsvDialect.Create(options)).WriteRow(row);
        return output.ToString();
    }
}
