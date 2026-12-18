using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvsort.UnitTests;

/// <summary><c>Table.__init__</c> with a <c>TypeTester</c> (<c>agate/table/__init__.py</c> lines 73-142).</summary>
[TestClass]
public sealed class AgateTableTests
{
    private static AgateTypeTester Tester(bool noInference = false) => CsvkitColumnTypes.Get(new CsvkitTypeArguments(NoInference: noInference), CsvsortRunner.Clock);

    [TestMethod]
    public void Create_FloatsThatAreNumbers_MakeANumberColumn()
    {
        AgateTable table = AgateTable.Create([[1.0, "x"], [2.5, "y"]], ["n", "s"], Tester(), _ => { }, ignoreNamesNotSpecified: false);

        Assert.IsInstanceOfType<AgateNumber>(table.ColumnTypes[0]);
        Assert.AreEqual("1.0", table.Rows[0][0]!.ToString());
    }

    [TestMethod]
    public void Create_FloatBesideADate_MakesTextNotDate()
    {
        AgateTable table = AgateTable.Create([[1.0], ["2020-01-01"]], ["d"], Tester(), _ => { }, ignoreNamesNotSpecified: false);

        Assert.IsInstanceOfType<AgateText>(table.ColumnTypes[0]);
        Assert.AreEqual("1.0", table.Rows[0][0]);
    }

    [TestMethod]
    public void Create_FloatWithoutInference_StaysText()
    {
        AgateTable table = AgateTable.Create([[1.0]], ["n"], Tester(noInference: true), _ => { }, ignoreNamesNotSpecified: false);

        Assert.IsInstanceOfType<AgateText>(table.ColumnTypes[0]);
    }

    [TestMethod]
    public void Create_FloatInAShortRowsColumn_IgnoresRowsWithoutTheColumn()
    {
        AgateTable table = AgateTable.Create([["a"], ["b", 2.0]], ["s", "n"], Tester(), _ => { }, ignoreNamesNotSpecified: false);

        Assert.IsInstanceOfType<AgateNumber>(table.ColumnTypes[1]);
        Assert.IsNull(table.Rows[0][1]);
    }

    [TestMethod]
    public void Create_NoNamesAndNoRows_HasNoColumns()
    {
        List<string> warnings = [];

        AgateTable table = AgateTable.Create([], [], Tester(), warnings.Add, ignoreNamesNotSpecified: false);

        Assert.IsEmpty(table.ColumnNames);
        Assert.IsEmpty(warnings);
    }

    [TestMethod]
    public void Create_NoNamesIgnoringTheWarning_WarnsNothing()
    {
        List<string> warnings = [];

        AgateTable table = AgateTable.Create([["x", "y", "z"]], null, Tester(), warnings.Add, ignoreNamesNotSpecified: true);

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, table.ColumnNames.ToArray());
        Assert.IsEmpty(warnings);
    }

    [TestMethod]
    public void Create_RowLongerThanTheNames_RaisesValueError()
    {
        PythonException error = Assert.ThrowsExactly<PythonException>(() => AgateTable.Create([["1"], ["1", "2"]], ["a"], Tester(), _ => { }, ignoreNamesNotSpecified: false));

        Assert.AreEqual("Row 1 has 2 values, but Table only has 1 columns.", error.Message);
    }
}
