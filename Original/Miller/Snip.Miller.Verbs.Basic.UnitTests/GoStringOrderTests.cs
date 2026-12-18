namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class GoStringOrderTests
{
    [TestMethod]
    [DataRow("a", "b", -1)]
    [DataRow("b", "a", 1)]
    [DataRow("ab", "a", 1)]
    [DataRow("a", "a", 0)]
    [DataRow("\uFFFD", "\U0001F600", -1)]
    [DataRow("\U0001F600", "\uE000", 1)]
    public void Compare_Strings_OrdersByCodePoint(string left, string right, int expectedSign)
    {
        int order = GoStringOrder.Compare(left, right);

        Assert.AreEqual(expectedSign, Math.Sign(order));
    }
}
