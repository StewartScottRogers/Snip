namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class Utf8OrdinalTests
{
    [TestMethod]
    [DataRow("a", "b", -1)]
    [DataRow("b", "a", 1)]
    [DataRow("a", "a", 0)]
    [DataRow("a", "ab", -1)]
    [DataRow("ab", "a", 1)]
    [DataRow("B", "a", -1)]
    [DataRow("\uFFFD", "\U0001F600", -1)]
    [DataRow("\U0001F600x", "\U0001F600y", -1)]
    public void Compare_TwoStrings_OrdersByCodePoint(string first, string second, int expected)
    {
        int order = Math.Sign(Utf8Ordinal.Compare(first, second));

        Assert.AreEqual(expected, order);
    }

}
