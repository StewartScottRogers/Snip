using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>
/// Pins csvkit 2.2.0's <c>CSVKitUtility</c> readers of <c>self.args</c> (<c>csvkit/cli.py</c>):
/// <c>_extract_csv_reader_kwargs</c> (lines 296-319), <c>_extract_csv_writer_kwargs</c> (321-330),
/// <c>get_column_offset</c> (391-394), <c>skip_lines</c> (396-404), <c>run</c>'s <c>--add-bom</c> (138-139)
/// and <c>additional_input_expected</c> (453-454).
/// </summary>
[TestClass]
public sealed class CommonArgumentsTests
{
    [TestMethod]
    public void ExtractCsvReaderArguments_NoOptions_GivesOnlyDoubleQuoteAndSkipInitialSpace()
    {
        CommonArguments arguments = CommonTestParser.Parse();

        CsvReaderArguments reader = arguments.ExtractCsvReaderArguments();

        Assert.AreEqual(new CsvDialectOptions { DoubleQuote = true, SkipInitialSpace = false }, reader.Options);
        Assert.IsNull(reader.FieldSizeLimit);
        Assert.IsNull(reader.Header);
    }

    [TestMethod]
    public void ExtractCsvReaderArguments_DialectOptions_PassesEachThrough()
    {
        CommonArguments arguments = CommonTestParser.Parse("-d", ";", "-q", "'", "-u", "3", "-b", "-p", "\\", "-S", "-z", "12", "-H");

        CsvReaderArguments reader = arguments.ExtractCsvReaderArguments();

        CsvDialectOptions expected = new()
        {
            Delimiter = ";",
            QuoteChar = "'",
            Quoting = CsvQuoting.None,
            DoubleQuote = false,
            EscapeChar = "\\",
            SkipInitialSpace = true,
        };
        Assert.AreEqual(expected, reader.Options);
        Assert.AreEqual(12L, reader.FieldSizeLimit);
        Assert.IsFalse(reader.Header);
    }

    [TestMethod]
    public void ExtractCsvReaderArguments_TabsAndDelimiter_TabsOverrideDelimiter()
    {
        CommonArguments arguments = CommonTestParser.Parse("-d", ";", "-t");

        CsvReaderArguments reader = arguments.ExtractCsvReaderArguments();

        Assert.AreEqual("\t", reader.Options.Delimiter);
    }

    [TestMethod]
    public void ExtractCsvReaderArguments_EmptyDelimiter_IsNotGiven()
    {
        CommonArguments arguments = CommonTestParser.Parse("-d", string.Empty);

        CsvReaderArguments reader = arguments.ExtractCsvReaderArguments();

        Assert.IsNull(reader.Options.Delimiter);
    }

    [TestMethod]
    [DataRow("9223372036854775808")]
    [DataRow("-9223372036854775809")]
    public void ExtractCsvReaderArguments_FieldSizeLimitPastCLong_RaisesOverflowError(string limit)
    {
        CommonArguments arguments = CommonTestParser.Parse("-z", limit);

        PythonException error = Assert.ThrowsExactly<PythonException>(arguments.ExtractCsvReaderArguments);

        Assert.AreEqual("OverflowError", error.TypeName);
        Assert.AreEqual("Python int too large to convert to C long", error.Message);
    }

    [TestMethod]
    public void ExtractCsvReaderArguments_TabsOverridden_RaisesAttributeError()
    {
        CommonArguments arguments = new(CommonTestParser.ParseOutcome([], "t").Values!);

        PythonException error = Assert.ThrowsExactly<PythonException>(arguments.ExtractCsvReaderArguments);

        Assert.AreEqual("AttributeError", error.TypeName);
        Assert.AreEqual("'Namespace' object has no attribute 'tabs'", error.Message);
    }

    [TestMethod]
    public void CreateReader_HeaderFalseAndLineNumbers_NumbersTheFirstRowOne()
    {
        CsvReaderArguments reader = CommonTestParser.Parse("-H").ExtractCsvReaderArguments();

        AgateCsvReader agate = reader.CreateReader(["a,b\n"], lineNumbers: true);

        CollectionAssert.AreEqual(new object?[] { "1", "a", "b" }, agate.ReadRow()!.ToArray());
    }

    [TestMethod]
    [DataRow("-H", false)]
    [DataRow("-z", true)]
    public void ToTableOptions_CarriesTheDialectFieldSizeLimitAndHeader(string flag, bool header)
    {
        CsvReaderArguments reader = (flag == "-z" ? CommonTestParser.Parse("-z", "7") : CommonTestParser.Parse(flag)).ExtractCsvReaderArguments();

        Snip.Csvkit.Agate.Table.AgateCsvTableOptions options = reader.ToTableOptions();

        Assert.AreSame(reader.Options, options.Dialect);
        Assert.AreEqual(reader.FieldSizeLimit, options.FieldSizeLimit);
        Assert.AreEqual(header, options.Header);
    }

    [TestMethod]
    public void CreateReader_HeaderNotGiven_NamesTheLineNumberColumn()
    {
        CsvReaderArguments reader = CommonTestParser.Parse().ExtractCsvReaderArguments();

        AgateCsvReader agate = reader.CreateReader(["a,b\n"], lineNumbers: true);

        CollectionAssert.AreEqual(new object?[] { "line_numbers", "a", "b" }, agate.ReadRow()!.ToArray());
    }

    [TestMethod]
    [DataRow(new string[] { "-l" }, true)]
    [DataRow(new string[] { "--linenumbers" }, true)]
    [DataRow(new string[0], false)]
    public void ExtractCsvWriterLineNumbers_LineNumbersOption_AsksForLineNumbers(string[] options, bool expected)
    {
        CommonArguments arguments = CommonTestParser.Parse(options);

        bool lineNumbers = arguments.ExtractCsvWriterLineNumbers();

        Assert.AreEqual(expected, lineNumbers);
    }

    [TestMethod]
    public void ExtractCsvWriterLineNumbers_LineNumbersOverridden_IsFalse()
    {
        CommonArguments arguments = new(CommonTestParser.ParseOutcome([], "l").Values!);

        Assert.IsFalse(arguments.ExtractCsvWriterLineNumbers());
    }

    [TestMethod]
    public void GetColumnOffset_ZeroOrNot_IsZeroOrOne()
    {
        Assert.AreEqual(0, CommonTestParser.Parse("--zero").GetColumnOffset());
        Assert.AreEqual(1, CommonTestParser.Parse().GetColumnOffset());
    }

    [TestMethod]
    [DataRow("2", new[] { "c\n", "d\n" })]
    [DataRow("0", new[] { "a\n", "b\n", "c\n", "d\n" })]
    [DataRow("-3", new[] { "a\n", "b\n", "c\n", "d\n" })]
    [DataRow("9", new string[0])]
    public void SkipLines_SkipLinesOption_SkipsThatManyLines(string count, string[] expected)
    {
        CommonArguments arguments = CommonTestParser.Parse("--skip-lines", count);

        IEnumerable<string> lines = arguments.SkipLines(["a\n", "b\n", "c\n", "d\n"]);

        CollectionAssert.AreEqual(expected, lines.ToArray());
    }

    [TestMethod]
    public void SkipLines_ValueNotAnInteger_RaisesValueError()
    {
        CommonArguments arguments = CommonTestParser.FromValues(new() { ["skip_lines"] = "2" });

        PythonException error = Assert.ThrowsExactly<PythonException>(() => arguments.SkipLines([]));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("skip_lines argument must be an int", error.Message);
    }

    [TestMethod]
    public void WriteByteOrderMarkWhenAsked_AddBom_WritesUtf8Bom()
    {
        using MemoryStream asked = new();
        using MemoryStream notAsked = new();

        CommonTestParser.Parse("--add-bom").WriteByteOrderMarkWhenAsked(asked);
        CommonTestParser.Parse().WriteByteOrderMarkWhenAsked(notAsked);

        CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, asked.ToArray());
        Assert.AreEqual(0L, notAsked.Length);
    }

    [TestMethod]
    [DataRow(true, new string[0], true)]
    [DataRow(true, new[] { "data.csv" }, false)]
    [DataRow(false, new string[0], false)]
    public void AdditionalInputExpected_TerminalAndFile_IsTrueOnlyForTerminalWithoutFile(bool terminal, string[] options, bool expected)
    {
        CommonArguments arguments = CommonTestParser.Parse(options);

        Assert.AreEqual(expected, arguments.AdditionalInputExpected(terminal));
    }

    [TestMethod]
    public void IsTrue_PythonValues_FollowsPythonTruth()
    {
        Assert.IsFalse(CommonArguments.IsTrue(null));
        Assert.IsFalse(CommonArguments.IsTrue(false));
        Assert.IsFalse(CommonArguments.IsTrue(string.Empty));
        Assert.IsFalse(CommonArguments.IsTrue(BigInteger.Zero));
        Assert.IsFalse(CommonArguments.IsTrue(new List<object?>()));
        Assert.IsTrue(CommonArguments.IsTrue("x"));
        Assert.IsTrue(CommonArguments.IsTrue(BigInteger.One));
        Assert.IsTrue(CommonArguments.IsTrue(new List<object?> { "x" }));
        Assert.IsTrue(CommonArguments.IsTrue(1.5));
    }

    [TestMethod]
    public void GetAttributeOrNone_MissingDestination_IsNull()
    {
        CommonArguments arguments = CommonTestParser.FromValues([]);

        Assert.IsNull(arguments.GetAttributeOrNone("columns"));
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        CommonArguments arguments = CommonTestParser.Parse();

        Assert.ThrowsExactly<ArgumentNullException>(() => new CommonArguments(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => arguments.SkipLines(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => arguments.WriteByteOrderMarkWhenAsked(null!));
    }
}
