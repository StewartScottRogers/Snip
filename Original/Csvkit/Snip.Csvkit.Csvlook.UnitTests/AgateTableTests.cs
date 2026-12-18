using Snip.Csvkit.Agate.Types.Inference;

namespace Snip.Csvkit.Csvlook.UnitTests;

/// <summary>agate 1.14.2's <c>Table.__init__</c> (agate/table/__init__.py lines 77-150).</summary>
[TestClass]
public sealed class AgateTableTests
{
    [TestMethod]
    [DataRow(null, DisplayName = "No header")]
    [DataRow(new string[0], DisplayName = "An empty header")]
    public void Create_OneColumnWithoutNames_WarnsWithAOneTuple(string[]? header)
    {
        List<PythonWarning> warnings = [];

        AgateTable table = AgateTable.Create([["x"]], header, new AgateTypeTester(), warnings.Add, warnColumnNames: true);

        CollectionAssert.AreEqual(new[] { "a" }, table.ColumnNames.ToArray());
        Assert.AreEqual("Column names not specified. \"('a',)\" will be used as names.", warnings.Single().Message);
    }

    [TestMethod]
    public void Create_NoNamesNoWarning_StaysQuiet()
    {
        AgateTable table = AgateTable.Create([["x", "y"]], null, new AgateTypeTester(), _ => Assert.Fail("No warning expected."), warnColumnNames: false);

        CollectionAssert.AreEqual(new[] { "a", "b" }, table.ColumnNames.ToArray());
    }

    [TestMethod]
    public void Create_NoNamesNoRows_HasNoColumns()
    {
        AgateTable table = AgateTable.Create([], null, new AgateTypeTester(), _ => Assert.Fail("No warning expected."), warnColumnNames: true);

        Assert.IsEmpty(table.ColumnNames);
        Assert.IsEmpty(table.Rows);
    }

    [TestMethod]
    public void Create_FloatField_CastsItsRepr()
    {
        AgateTable table = AgateTable.Create([[2.5]], ["n"], new AgateTypeTester(), _ => { }, warnColumnNames: true);

        Assert.AreEqual("2.5", table.Rows[0][0]!.ToString());
    }
}
