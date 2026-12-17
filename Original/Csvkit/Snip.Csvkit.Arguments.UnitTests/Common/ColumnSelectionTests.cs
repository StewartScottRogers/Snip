using Snip.Csvkit.Arguments.Common;

namespace Snip.Csvkit.Arguments.UnitTests.Common;

/// <summary>Pins csvkit 2.2.0's <c>get_rows_and_column_names_and_column_ids</c> (<c>csvkit/cli.py</c> lines 406-433).</summary>
[TestClass]
public sealed class ColumnSelectionTests
{
    private static readonly string[] Input = ["id,name,age\n", "1,a,30\n"];

    private static ColumnSelection Read(string[] options, string[] lines, bool lineNumbers = false)
    {
        CommonArguments arguments = CommonTestParser.ParseWithColumns(options);
        return ColumnSelection.Read(arguments, arguments.ExtractCsvReaderArguments(), lines, lineNumbers);
    }

    [TestMethod]
    public void Read_HeaderRow_NamesColumnsFromItAndSelects()
    {
        ColumnSelection selection = Read(["-c", "name"], Input);

        Assert.IsFalse(selection.ColumnNames.IsTuple);
        CollectionAssert.AreEqual(new object?[] { "id", "name", "age" }, selection.ColumnNames.Names.ToArray());
        CollectionAssert.AreEqual(new[] { 1 }, selection.ColumnIds.ToArray());
        Assert.HasCount(1, selection.Rows.ToList());
    }

    [TestMethod]
    public void Read_NoHeaderRow_MakesDefaultHeadersAndKeepsTheFirstRow()
    {
        ColumnSelection selection = Read(["-H", "-c", "1", "-C", "a"], Input);

        Assert.IsTrue(selection.ColumnNames.IsTuple);
        CollectionAssert.AreEqual(new object?[] { "a", "b", "c" }, selection.ColumnNames.Names.ToArray());
        Assert.IsEmpty(selection.ColumnIds);
        Assert.HasCount(2, selection.Rows.ToList());
    }

    [TestMethod]
    public void Read_LineNumbers_ShiftsColumnNumbersByOne()
    {
        ColumnSelection selection = Read(["-c", "1"], Input, lineNumbers: true);

        Assert.AreEqual("line_numbers", selection.ColumnNames.Names[0]);
        CollectionAssert.AreEqual(new[] { 1 }, selection.ColumnIds.ToArray());
    }

    [TestMethod]
    public void Read_SkipLinesAndNotColumns_SkipsThenExcludes()
    {
        ColumnSelection selection = Read(["-K", "1", "-C", "1"], ["# notice\n", .. Input]);

        CollectionAssert.AreEqual(new[] { 1, 2 }, selection.ColumnIds.ToArray());
    }

    [TestMethod]
    public void Read_EmptyInput_IsEmpty()
    {
        ColumnSelection selection = Read(["-c", "nope"], []);

        Assert.IsEmpty(selection.Rows);
        Assert.AreEqual(0, selection.ColumnNames.Count);
        Assert.IsEmpty(selection.ColumnIds);
    }

    [TestMethod]
    public void Read_NullArguments_Throws()
    {
        CommonArguments arguments = CommonTestParser.ParseWithColumns();

        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnSelection.Read(null!, arguments.ExtractCsvReaderArguments(), []));
        Assert.ThrowsExactly<ArgumentNullException>(() => ColumnSelection.Read(arguments, null!, []));
    }
}
