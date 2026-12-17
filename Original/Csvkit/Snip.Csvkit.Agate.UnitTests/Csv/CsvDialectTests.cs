using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>Pins CPython 3.14's <c>dialect_new</c> defaults and its validation errors (<c>Modules/_csv.c</c>).</summary>
[TestClass]
public sealed class CsvDialectTests
{
    [TestMethod]
    public void Create_NoOptions_TakesExcelDefaults()
    {
        CsvDialect dialect = CsvDialect.Create(new CsvDialectOptions());

        Assert.AreEqual(',', dialect.Delimiter);
        Assert.AreEqual('"', dialect.QuoteChar);
        Assert.AreEqual(CsvDialect.NotSet, dialect.EscapeChar);
        Assert.AreEqual("\r\n", dialect.LineTerminator);
        Assert.AreEqual(CsvQuoting.Minimal, dialect.Quoting);
        Assert.IsTrue(dialect.DoubleQuote);
        Assert.IsFalse(dialect.SkipInitialSpace);
        Assert.IsFalse(dialect.Strict);
    }

    [TestMethod]
    public void Create_NoQuoteCharWithoutQuoting_QuotesNone()
    {
        CsvDialect dialect = CsvDialect.Create(new CsvDialectOptions { NoQuoteChar = true, QuoteChar = "'" });

        Assert.AreEqual(CsvQuoting.None, dialect.Quoting);
        Assert.AreEqual(CsvDialect.NotSet, dialect.QuoteChar);
    }

    [TestMethod]
    public void Create_NoQuoteCharWithQuoting_RaisesQuotecharMustBeSet()
    {
        AssertRaises("TypeError", "quotechar must be set if quoting enabled", new() { NoQuoteChar = true, Quoting = CsvQuoting.Minimal });
    }

    [TestMethod]
    public void Create_LongCharacters_RaiseTypeError()
    {
        AssertRaises("TypeError", "\"delimiter\" must be a unicode character, not a string of length 2", new() { Delimiter = "ab" });
        AssertRaises("TypeError", "\"escapechar\" must be a unicode character or None, not a string of length 0", new() { EscapeChar = string.Empty });
        AssertRaises("TypeError", "\"quotechar\" must be a unicode character or None, not a string of length 2", new() { QuoteChar = "''" });
    }

    [TestMethod]
    public void Create_UnknownQuoting_RaisesBadQuoting()
    {
        AssertRaises("TypeError", "bad \"quoting\" value", new() { Quoting = (CsvQuoting)6 });
        AssertRaises("TypeError", "bad \"quoting\" value", new() { Quoting = (CsvQuoting)(-1) });
    }

    [TestMethod]
    public void Create_LineBreakOrSpaceCharacter_RaisesBadValue()
    {
        AssertRaises("ValueError", "bad delimiter value", new() { Delimiter = "\n" });
        AssertRaises("ValueError", "bad escapechar value", new() { EscapeChar = "\r" });
        AssertRaises("ValueError", "bad quotechar value", new() { QuoteChar = " ", SkipInitialSpace = true });
    }

    [TestMethod]
    public void Create_SpaceQuoteCharWithoutSkipInitialSpace_IsAllowed()
    {
        Assert.AreEqual(' ', CsvDialect.Create(new CsvDialectOptions { QuoteChar = " " }).QuoteChar);
    }

    [TestMethod]
    public void Create_CharacterInLineTerminator_RaisesBadValue()
    {
        AssertRaises("ValueError", "bad delimiter or lineterminator value", new() { Delimiter = "|", LineTerminator = "|\n" });
    }

    [TestMethod]
    public void Create_SameCharacterTwice_RaisesBadValue()
    {
        AssertRaises("ValueError", "bad delimiter or escapechar value", new() { EscapeChar = "," });
        AssertRaises("ValueError", "bad delimiter or quotechar value", new() { QuoteChar = "," });
        AssertRaises("ValueError", "bad escapechar or quotechar value", new() { EscapeChar = "\"" });
    }

    private static void AssertRaises(string typeName, string message, CsvDialectOptions options)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => CsvDialect.Create(options));
        Assert.AreEqual(typeName, error.TypeName);
        Assert.AreEqual(message, error.Message);
    }
}
