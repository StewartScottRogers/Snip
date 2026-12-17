using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvformat.UnitTests;

/// <summary>csvformat's <c>_extract_csv_writer_kwargs</c> (csvkit 2.2.0, <c>csvkit/utilities/csvformat.py</c>).</summary>
[TestClass]
public sealed class CsvformatArgumentsTests
{
    [TestMethod]
    public void ExtractCsvWriterOptions_NoOptions_PassesOnlyDoublequote()
    {
        CommonArguments values = Parse([]);

        CsvDialectOptions options = CsvformatArguments.ExtractCsvWriterOptions(values);

        Assert.AreEqual(new CsvDialectOptions { DoubleQuote = true }, options);
    }

    [TestMethod]
    public void ExtractCsvWriterOptions_EveryOutputOption_PassesEachValue()
    {
        CommonArguments values = Parse(["-D", ";", "-Q", "'", "-U", "1", "-B", "-P", "\\", "-M", "\r\n"]);

        CsvDialectOptions options = CsvformatArguments.ExtractCsvWriterOptions(values);

        Assert.AreEqual(new CsvDialectOptions { Delimiter = ";", QuoteChar = "'", Quoting = CsvQuoting.All, DoubleQuote = false, EscapeChar = "\\", LineTerminator = "\r\n" }, options);
    }

    [TestMethod]
    public void ExtractCsvWriterOptions_OutAsv_SetsBothSeparators()
    {
        CommonArguments values = Parse(["-A", "-M", "\n"]);

        CsvDialectOptions options = CsvformatArguments.ExtractCsvWriterOptions(values);

        Assert.AreEqual("\u001f", options.Delimiter);
        Assert.AreEqual("\u001e", options.LineTerminator);
    }

    [TestMethod]
    public void ExtractCsvWriterOptions_EmptyOutLineterminator_IsNotPassed()
    {
        CommonArguments values = Parse(["-M", string.Empty]);

        CsvDialectOptions options = CsvformatArguments.ExtractCsvWriterOptions(values);

        Assert.IsNull(options.LineTerminator);
    }

    [TestMethod]
    public void ExtractCsvWriterOptions_NullValues_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => CsvformatArguments.ExtractCsvWriterOptions(null!));
    }

    private static CommonArguments Parse(string[] arguments)
    {
        ArgumentParseOutcome outcome = CsvformatArguments.CreateParser(_ => null).Parse(arguments, new ArgumentParserConsole(_ => null, false, 0));
        return new CommonArguments(outcome.Values!);
    }
}
