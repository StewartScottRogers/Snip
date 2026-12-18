namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class OrderedGroupsTests
{
    [TestMethod]
    public void All_SeveralKeys_GroupsByNamesThenValuesInFirstSeenOrder()
    {
        OrderedGroups<List<int>> groups = new();
        groups.GetOrAdd("a", "1", () => []).Add(1);
        groups.GetOrAdd("b", "1", () => []).Add(2);
        groups.GetOrAdd("a", "2", () => []).Add(3);
        groups.GetOrAdd("a", "1", () => []).Add(4);

        string order = string.Join(';', groups.All().Select(bucket => string.Join(',', bucket)));

        Assert.AreEqual("1,4;3;2", order);
    }
}
