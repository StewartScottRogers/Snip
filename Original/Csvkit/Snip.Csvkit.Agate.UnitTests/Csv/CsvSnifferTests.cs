using Snip.Csvkit.Agate.Csv;

namespace Snip.Csvkit.Agate.UnitTests.Csv;

/// <summary>
/// Pins CPython 3.14's <c>csv.Sniffer.sniff</c> (<c>Lib/csv.py</c>, <c>_guess_quote_and_delimiter</c> and
/// <c>_guess_delimiter</c>) as read from source; no Python binary exists to measure (ADR-0066).
/// </summary>
[TestClass]
public sealed class CsvSnifferTests
{
    [TestMethod]
    public void Sniff_CommaSample_ChoosesCommaAndDoubleQuote()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("é,b\nc,d\ne,f\n");

        Assert.AreEqual(",", dialect.Delimiter);
        Assert.AreEqual("\"", dialect.QuoteChar);
        Assert.IsFalse(dialect.SkipInitialSpace);
        Assert.IsFalse(dialect.DoubleQuote);
        Assert.AreEqual("\r\n", dialect.LineTerminator);
        Assert.AreEqual(CsvQuoting.Minimal, dialect.Quoting);
    }

    [TestMethod]
    public void Sniff_TabSemicolonAndPipeSamples_ChooseThatDelimiter()
    {
        Assert.AreEqual("\t", CsvSniffer.Sniff("a\tb\n1\t2\n", AgateSniffer.PossibleDelimiters).Delimiter);
        Assert.AreEqual(";", CsvSniffer.Sniff("a;b\n1;2\n", AgateSniffer.PossibleDelimiters).Delimiter);
        Assert.AreEqual("|", CsvSniffer.Sniff("a|b\n1|2\n", AgateSniffer.PossibleDelimiters).Delimiter);
    }

    [TestMethod]
    public void Sniff_QuotedFieldsBetweenDelimiters_ChoosesQuoteAndDelimiterFromThem()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("x;'a';'b'\n");

        Assert.AreEqual(";", dialect.Delimiter);
        Assert.AreEqual("'", dialect.QuoteChar);
    }

    [TestMethod]
    public void Sniff_QuotedFieldAtLineStart_ChoosesTheDelimiterAfterIt()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("\"a\",b\n");

        Assert.AreEqual(",", dialect.Delimiter);
        Assert.AreEqual("\"", dialect.QuoteChar);
    }

    [TestMethod]
    public void Sniff_QuotedFieldAtLineEnd_ChoosesTheDelimiterBeforeIt()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("a|\"b\"\n");

        Assert.AreEqual("|", dialect.Delimiter);
    }

    [TestMethod]
    public void Sniff_SpaceAfterEachDelimiterBeforeQuotes_SkipsInitialSpace()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("a, \"b\", \"c\"\n");

        Assert.AreEqual(",", dialect.Delimiter);
        Assert.IsTrue(dialect.SkipInitialSpace);
    }

    [TestMethod]
    public void Sniff_SpaceAfterEachDelimiter_PrefersCommaAndSkipsInitialSpace()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("a, b, c\n1, 2, 3\n");

        Assert.AreEqual(",", dialect.Delimiter);
        Assert.IsTrue(dialect.SkipInitialSpace);
    }

    [TestMethod]
    public void Sniff_DoubledQuotesInsideQuotedField_SetsDoubleQuote()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("a,\"b\"\"c\",d\n");

        Assert.AreEqual(",", dialect.Delimiter);
        Assert.IsTrue(dialect.DoubleQuote);
    }

    [TestMethod]
    public void Sniff_SeveralCandidatesNonePreferred_ChoosesTheHighestCharacter()
    {
        Assert.AreEqual("|", CsvSniffer.Sniff("a|b#c\n1|2#3\n").Delimiter);
    }

    [TestMethod]
    public void Sniff_SeveralCandidatesAcrossChunks_KeepsReadingThenPrefersComma()
    {
        string sample = string.Concat(Enumerable.Repeat("a,b;c\n", 12));

        Assert.AreEqual(",", CsvSniffer.Sniff(sample).Delimiter);
    }

    [TestMethod]
    public void Sniff_UnevenCounts_ChoosesTheCharacterWhoseModeHolds()
    {
        Assert.AreEqual("b", CsvSniffer.Sniff("a,b\na,b,c\na,b,c\n").Delimiter);
    }

    [TestMethod]
    public void Sniff_NoDelimiter_RaisesCouldNotDetermineDelimiter()
    {
        CsvException letters = Assert.ThrowsExactly<CsvException>(() => CsvSniffer.Sniff("abc\ndef\n"));
        CsvException empty = Assert.ThrowsExactly<CsvException>(() => CsvSniffer.Sniff(string.Empty));

        Assert.AreEqual("Could not determine delimiter", letters.Message);
        Assert.AreEqual(letters.Message, empty.Message);
    }

    [TestMethod]
    public void Sniff_QuotedDelimiterNotACandidate_FallsBackToFrequencies()
    {
        CsvException error = Assert.ThrowsExactly<CsvException>(() => CsvSniffer.Sniff("\"a\",\"b\"\n", ['|']));

        Assert.AreEqual("Could not determine delimiter", error.Message);
    }

    [TestMethod]
    public void Sniff_QuotedLinesWithoutDelimiter_KeepsQuoteAndGuessesFromFrequencies()
    {
        CsvDialectOptions dialect = CsvSniffer.Sniff("'a'\n'b'\n");

        Assert.AreEqual("'", dialect.Delimiter);
        Assert.AreEqual("'", dialect.QuoteChar);
    }
}
