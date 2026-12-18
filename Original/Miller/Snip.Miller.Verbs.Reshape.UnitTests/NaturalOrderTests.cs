namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NaturalOrderTests
{
    [TestMethod]
    [DataRow("a2", "a10", true)]
    [DataRow("a10", "a2", false)]
    [DataRow("1", "01", true)]
    [DataRow("01", "1", true)]
    [DataRow("a", "a", true)]
    [DataRow("a1", "a", false)]
    [DataRow("a", "a1", true)]
    [DataRow("1a", "1", false)]
    [DataRow("x1y2", "x1y10", true)]
    [DataRow("b", "a", false)]
    [DataRow("", "a", false)]
    [DataRow("a", "", false)]
    [DataRow("99999999999999999999", "99999999999999999998", false)]
    [DataRow("2b", "2a", false)]
    public void Precedes_TwoStrings_FollowsNatsortCompare(string first, string second, bool expected)
    {
        bool precedes = NaturalOrder.Precedes(first, second);

        Assert.AreEqual(expected, precedes);
    }
}
