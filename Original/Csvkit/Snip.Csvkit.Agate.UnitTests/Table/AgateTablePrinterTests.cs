using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary>
/// agate 1.14.2's <c>print_table</c> (agate/table/print_table.py), with the limits csvlook cannot reach. The ellipsis
/// row is written after the widths are fixed (lines 85-117, 155-156), so its <c>...</c> may overflow a narrow column.
/// </summary>
[TestClass]
public sealed class AgateTablePrinterTests
{
    [TestMethod]
    public void Print_MoreRowsThanMaxRows_EndsWithARowOfEllipses()
    {
        AgateTable table = Table(["n", "t"], ["1.5", "x"], ["2", "y"], ["3", "z"]);

        string printed = Print(table, new AgateTablePrintLimits(2, null, null, 3));

        Assert.AreEqual("|   n | t |\n| --- | - |\n| 1.5 | x |\n| 2.0 | y |\n| ... | ... |\n", printed);
    }

    [TestMethod]
    public void Print_NegativeMaxRows_PrintsNoRowsAndTheEllipsisRow()
    {
        AgateTable table = Table(["n"], ["1"]);

        string printed = Print(table, new AgateTablePrintLimits(-1, null, null, 3));

        Assert.AreEqual("| n |\n| - |\n| ... |\n", printed);
    }

    [TestMethod]
    public void Print_NoLimits_PrintsEveryRowAndEveryPlace()
    {
        AgateTable table = Table(["n"], ["1.23456"]);

        string printed = Print(table, new AgateTablePrintLimits(null, null, null, null));

        Assert.AreEqual("|       n |\n| ------- |\n| 1.23456 |\n", printed);
    }

    [TestMethod]
    public void Print_LongColumnName_CutsItToTheWidth()
    {
        AgateTable table = Table(["number"], ["1"]);

        string printed = Print(table, new AgateTablePrintLimits(null, null, 5, 3));

        Assert.AreEqual("| nu... |\n| ----- |\n|     1 |\n", printed);
    }

    private static AgateTable Table(string[] names, params string[][] rows)
    {
        AgateTypeTester tester = new(types: [new AgateNumber(), new AgateText()]);
        return AgateTable.Create([.. rows.Select(row => (IReadOnlyList<object?>)[.. row])], [.. names], tester, new AgateWarnings(TextWriter.Null, false), AgateWarningSite.FromCsvTable);
    }

    private static string Print(AgateTable table, AgateTablePrintLimits limits)
    {
        using StringWriter output = new();
        AgateTablePrinter.Print(table, output, limits, AgateTablePrinter.NumberTruncation);
        return output.ToString();
    }
}
