using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.In2csv.Table;

namespace Snip.Csvkit.In2csv.UnitTests.Table;

/// <summary>agate 1.14.2's <c>from_csv</c> sniffing (<c>agate/table/from_csv.py</c> lines 66-85) and CPython's <c>csv.reader(dialect=..., **kwargs)</c>.</summary>
[TestClass]
public sealed class CsvTableReaderTests
{
    [TestMethod]
    public void Override_NoKeywordArguments_KeepsTheDialect()
    {
        CsvDialectOptions dialect = new() { Delimiter = ";", QuoteChar = "'", DoubleQuote = false, SkipInitialSpace = true, Quoting = CsvQuoting.All };

        Assert.AreEqual(dialect, CsvTableReader.Override(dialect, new CsvDialectOptions()));
    }

    [TestMethod]
    public void Override_KeywordArguments_WinOverTheDialect()
    {
        CsvDialectOptions keywords = new() { Delimiter = "|", QuoteChar = "\"", DoubleQuote = true, SkipInitialSpace = false, Quoting = CsvQuoting.Minimal };

        Assert.AreEqual(keywords, CsvTableReader.Override(new CsvDialectOptions { Delimiter = ";", Quoting = CsvQuoting.All }, keywords));
    }

    [TestMethod]
    [DataRow("abc", 2, "ab", DisplayName = "The first characters")]
    [DataRow("a\U0001F600b", 2, "a\U0001F600", DisplayName = "A surrogate pair is one code point")]
    [DataRow("ab", 5, "ab", DisplayName = "Fewer characters than asked for")]
    public void FirstCodePoints_Text_TakesCodePoints(string text, int count, string expected)
    {
        Assert.AreEqual(expected, CsvTableReader.FirstCodePoints(text, count));
    }
}
