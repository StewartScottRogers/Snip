using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.UnitTests.Ast;

[TestClass]
public sealed class SqlListTests
{
    [TestMethod]
    public void Equals_SameItemsInOrder_IsTrueAndHashesAlike()
    {
        SqlList<string> first = ["a", "b"];
        SqlList<string> second = new(new List<string> { "a", "b" });

        Assert.AreEqual(first, second);
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    [DataRow("b", "a")]
    [DataRow("a", "c")]
    public void Equals_DifferentItemsOrOrder_IsFalse(string first, string second)
    {
        SqlList<string> list = ["a", "b"];

        Assert.AreNotEqual(list, (SqlList<string>)[first, second]);
    }

    [TestMethod]
    public void Equals_NullOrAnotherType_IsFalse()
    {
        SqlList<string> list = ["a"];

        Assert.IsFalse(list.Equals(null));
        Assert.IsFalse(list.Equals((object)"a"));
    }

    [TestMethod]
    public void Constructor_CopiesItsItems()
    {
        List<int> items = [1, 2];
        SqlList<int> list = new(items);

        items.Add(3);

        Assert.HasCount(2, list);
        Assert.AreEqual(2, list[1]);
        CollectionAssert.AreEqual(new[] { 1, 2 }, list.ToArray());
    }

    [TestMethod]
    public void Constructor_NoItems_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SqlList<int>(null!));
    }

    [TestMethod]
    public void ToString_Items_PrintsThemInBrackets()
    {
        SqlList<int> list = [1, 2];

        Assert.AreEqual("[1, 2]", list.ToString());
    }

    [TestMethod]
    public void GetEnumerator_NonGeneric_GivesEachItem()
    {
        System.Collections.IEnumerable list = (SqlList<int>)[7];
        List<object> seen = [];

        foreach (object item in list)
        {
            seen.Add(item);
        }

        CollectionAssert.AreEqual(new object[] { 7 }, seen);
    }
}
