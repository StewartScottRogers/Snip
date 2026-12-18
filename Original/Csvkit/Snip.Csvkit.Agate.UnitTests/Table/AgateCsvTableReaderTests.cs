using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary><c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 7-107) and the dialect <c>csv.reader</c> builds from a sniffed one and keyword arguments.</summary>
[TestClass]
public sealed class AgateCsvTableReaderTests
{
    private static readonly AgateCsvTableOptions NoSniffing = new(new CsvDialectOptions()) { SniffLimit = BigInteger.Zero };

    [TestMethod]
    public void Read_HeaderAndRows_InfersTypesAndCasts()
    {
        AgateTable table = Read(["n,v\n", "a,1\n"], NoSniffing);

        CollectionAssert.AreEqual(new[] { "n", "v" }, table.ColumnNames.ToArray());
        Assert.AreEqual("a", table.Rows[0][0]);
        Assert.AreEqual("1", table.Rows[0][1]!.ToString());
        Assert.IsInstanceOfType<PythonDecimal>(table.Rows[0][1]);
    }

    [TestMethod]
    public void Read_NoHeader_NamesTheColumnsByLetterQuietlyUnderTheFilter()
    {
        using StringWriter error = new();

        AgateTable table = Read(["x,y\n"], NoSniffing with { Header = false }, new AgateWarnings(error, true));

        CollectionAssert.AreEqual(new[] { "a", "b" }, table.ColumnNames.ToArray());
        Assert.HasCount(1, table.Rows);
        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Read_EmptyInput_HasNoColumns()
    {
        AgateTable table = Read([], NoSniffing);

        Assert.IsEmpty(table.ColumnNames);
    }

    [TestMethod]
    public void Read_SniffEverything_FindsTheDelimiter()
    {
        AgateTable table = Read(["#\n", "a;b\n", "1;2\n"], new AgateCsvTableOptions(new CsvDialectOptions()) { SkipLines = 1 });

        CollectionAssert.AreEqual(new[] { "a", "b" }, table.ColumnNames.ToArray());
    }

    [TestMethod]
    public void Read_SniffASample_FindsTheDelimiterAndReadsEveryRow()
    {
        AgateTable table = Read(["a|b\n", "1|2\n", "3|4\n"], new AgateCsvTableOptions(new CsvDialectOptions()) { SniffLimit = 1024 });

        Assert.HasCount(2, table.Rows);
        Assert.HasCount(2, table.ColumnNames);
    }

    [TestMethod]
    public void Read_SniffingFails_WarnsAndKeepsTheGivenDialect()
    {
        using StringWriter error = new();

        AgateTable table = Read(["a\n", "1\n"], new AgateCsvTableOptions(new CsvDialectOptions()) { SniffLimit = 1024 }, new AgateWarnings(error, false));

        CollectionAssert.AreEqual(new[] { "a" }, table.ColumnNames.ToArray());
        StringAssert.StartsWith(error.ToString(), "agate/table/from_csv.py:83: RuntimeWarning: ");
    }

    [TestMethod]
    public void Read_LineNumbers_AddsTheReadersColumn()
    {
        AgateTable table = Read(["a\n", "x\n"], NoSniffing with { LineNumbers = true });

        CollectionAssert.AreEqual(new[] { "line_numbers", "a" }, table.ColumnNames.ToArray());
    }

    [TestMethod]
    public void Read_RowLimit_ReadsNoMoreRows()
    {
        AgateTable table = Read(["a\n", "1\n", "2\n"], NoSniffing with { RowLimit = 1 });

        Assert.HasCount(1, table.Rows);
    }

    [TestMethod]
    public void Read_RowLimitBeyondIntRange_ReadsEveryRow()
    {
        AgateTable table = Read(["a\n", "1\n", "2\n"], NoSniffing with { RowLimit = long.MaxValue });

        Assert.HasCount(2, table.Rows);
    }

    [TestMethod]
    [DataRow(-1, DisplayName = "Negative")]
    [DataRow(9223372036854775808.0, DisplayName = "Past sys.maxsize")]
    public void Read_RowLimitIsliceRefuses_RaisesValueError(double rowLimit)
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => Read(["a\n", "1\n"], NoSniffing with { RowLimit = new BigInteger(rowLimit) }));

        Assert.AreEqual("ValueError", error.TypeName);
        Assert.AreEqual("Stop argument for islice() must be None or an integer: 0 <= x <= sys.maxsize.", error.Message);
    }

    [TestMethod]
    public void Read_ShortStandardInputAfterSkippedLines_SniffsAnEmptySample()
    {
        using StringWriter error = new();

        Read(["#\n", "a;b\n"], new AgateCsvTableOptions(new CsvDialectOptions()) { SkipLines = 1, SniffLimit = 1024 }, new AgateWarnings(error, false), isStandardInput: true);

        StringAssert.Contains(error.ToString(), "Could not determine delimiter");
    }

    [TestMethod]
    public void Read_StandardInputChunkCutsACharacter_DropsIt()
    {
        using StringWriter error = new();
        string skipped = new string('x', AgateCsvInput.TextChunkBytes - 2) + "\n";
        string[] afterChunk = ["\U0001F600a;b\n", "x;z\n", "x;z\n", "x;z\n"];

        Read([skipped, .. afterChunk], new AgateCsvTableOptions(new CsvDialectOptions()) { SkipLines = 1, SniffLimit = 1024 }, new AgateWarnings(error, false), isStandardInput: true);

        Assert.AreEqual(string.Empty, error.ToString());
    }

    [TestMethod]
    public void Merge_NoSniffedDialect_KeepsTheGivenArguments()
    {
        CsvDialectOptions given = new() { Delimiter = "|" };

        CsvDialectOptions merged = AgateCsvTableReader.Merge(given, null);

        Assert.AreSame(given, merged);
    }

    [TestMethod]
    public void Merge_EveryArgumentGiven_KeepsThemAll()
    {
        CsvDialectOptions given = new() { Delimiter = "|", DoubleQuote = true, QuoteChar = "'", Quoting = CsvQuoting.All, SkipInitialSpace = false, LineTerminator = "\n", EscapeChar = "/", Strict = true };

        CsvDialectOptions merged = AgateCsvTableReader.Merge(given, new CsvDialectOptions { Delimiter = ";", DoubleQuote = false, QuoteChar = "\"", Quoting = CsvQuoting.Minimal, SkipInitialSpace = true, LineTerminator = "\r\n", EscapeChar = "\\", Strict = false });

        Assert.AreEqual(given, merged);
    }

    [TestMethod]
    public void Merge_SniffedDialect_GivenArgumentsWin()
    {
        CsvDialectOptions given = new() { Delimiter = "|" };
        CsvDialectOptions sniffed = new() { Delimiter = ";", DoubleQuote = false, QuoteChar = "'", Quoting = CsvQuoting.Minimal, SkipInitialSpace = true, LineTerminator = "\r\n", EscapeChar = "\\", Strict = false };

        CsvDialectOptions merged = AgateCsvTableReader.Merge(given, sniffed);

        Assert.AreEqual(sniffed with { Delimiter = "|" }, merged);
    }

    private static AgateTable Read(IReadOnlyList<string> lines, AgateCsvTableOptions options, AgateWarnings? warnings = null, bool isStandardInput = false) =>
        AgateCsvTableReader.Read(
            AgateCsvInput.FromLines(lines, isStandardInput),
            options,
            new AgateTypeTester(types: [new AgateNumber(), new AgateText()]),
            warnings ?? new AgateWarnings(TextWriter.Null, false));
}
