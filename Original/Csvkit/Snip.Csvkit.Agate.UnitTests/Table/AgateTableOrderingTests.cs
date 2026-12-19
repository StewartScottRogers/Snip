using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Agate.UnitTests.Table;

/// <summary><c>Table.order_by</c> (<c>agate/table/order_by.py</c>) with csvsort's <c>ignore_case_sort</c> (csvsort.py lines 8-16).</summary>
[TestClass]
public sealed class AgateTableOrderingTests
{
    private static readonly AgateTable Table = new(["s", "n"], [new AgateText(), new AgateText()], [["b", "1"], ["A", "2"], [null, "3"], ["a", "4"]]);

    [TestMethod]
    public void OrderBy_Ascending_PutsNullsLast()
    {
        AgateTable sorted = AgateTableOrdering.OrderBy(Table, [0], ignoreCase: false, reverse: false);

        CollectionAssert.AreEqual(new[] { "2", "4", "1", "3" }, sorted.Rows.Select(row => row[1]).ToArray());
    }

    [TestMethod]
    public void OrderBy_IgnoreCaseReverse_KeepsEqualKeysInOrder()
    {
        AgateTable sorted = AgateTableOrdering.OrderBy(Table, [0], ignoreCase: true, reverse: true);

        CollectionAssert.AreEqual(new[] { "3", "1", "2", "4" }, sorted.Rows.Select(row => row[1]).ToArray());
    }

    [TestMethod]
    public void OrderBy_NoRows_ReturnsNoRows()
    {
        AgateTable sorted = AgateTableOrdering.OrderBy(Table with { Rows = [] }, [0], ignoreCase: false, reverse: false);

        Assert.IsEmpty(sorted.Rows);
    }
}
