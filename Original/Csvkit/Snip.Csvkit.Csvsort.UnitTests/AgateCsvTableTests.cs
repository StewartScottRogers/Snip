using System.Numerics;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary><c>Table.from_csv</c> (<c>agate/table/from_csv.py</c> lines 7-107) and the dialect <c>csv.reader</c> builds from a sniffed one and keyword arguments.</summary>
[TestClass]
public sealed class AgateCsvTableTests
{
    [TestMethod]
    public void Read_HeaderAndRows_InfersTypesAndCasts()
    {
        AgateTable table = AgateCsvTable.Read(["n,v\n", "a,1\n"], isStandardInput: false, BigInteger.Zero, BigInteger.Zero, new CsvReaderArguments(new CsvDialectOptions(), null, null), new AgateTypeTester(types: CsvkitColumnTypes.Get(new CsvkitTypeArguments()).PossibleTypes), _ => { });

        CollectionAssert.AreEqual(new[] { "n", "v" }, table.ColumnNames.ToArray());
        Assert.AreEqual("a", table.Rows[0][0]);
        Assert.AreEqual(true, table.Rows[0][1]);
    }

    [TestMethod]
    public void Read_NoHeader_NamesTheColumnsByLetter()
    {
        List<string> warnings = [];

        AgateTable table = AgateCsvTable.Read(["x,y\n"], isStandardInput: false, BigInteger.Zero, BigInteger.Zero, new CsvReaderArguments(new CsvDialectOptions(), null, false), new AgateTypeTester(types: [new Agate.Types.Values.AgateText()]), warnings.Add);

        CollectionAssert.AreEqual(new[] { "a", "b" }, table.ColumnNames.ToArray());
        Assert.HasCount(1, table.Rows);
        Assert.IsEmpty(warnings);
    }

    [TestMethod]
    public void Merge_NoSniffedDialect_KeepsTheGivenArguments()
    {
        CsvDialectOptions given = new() { Delimiter = "|" };

        CsvDialectOptions merged = AgateCsvTable.Merge(given, null);

        Assert.AreSame(given, merged);
    }

    [TestMethod]
    public void Merge_EveryArgumentGiven_KeepsThemAll()
    {
        CsvDialectOptions given = new() { Delimiter = "|", DoubleQuote = true, QuoteChar = "'", Quoting = CsvQuoting.All, SkipInitialSpace = false, LineTerminator = "\n", EscapeChar = "/", Strict = true };

        CsvDialectOptions merged = AgateCsvTable.Merge(given, new CsvDialectOptions { Delimiter = ";", DoubleQuote = false, QuoteChar = "\"", Quoting = CsvQuoting.Minimal, SkipInitialSpace = true, LineTerminator = "\r\n", EscapeChar = "\\", Strict = false });

        Assert.AreEqual(given, merged);
    }

    [TestMethod]
    public void Merge_SniffedDialect_GivenArgumentsWin()
    {
        CsvDialectOptions given = new() { Delimiter = "|" };
        CsvDialectOptions sniffed = new() { Delimiter = ";", DoubleQuote = false, QuoteChar = "'", Quoting = CsvQuoting.Minimal, SkipInitialSpace = true, LineTerminator = "\r\n", EscapeChar = "\\", Strict = false };

        CsvDialectOptions merged = AgateCsvTable.Merge(given, sniffed);

        Assert.AreEqual(sniffed with { Delimiter = "|" }, merged);
    }
}
