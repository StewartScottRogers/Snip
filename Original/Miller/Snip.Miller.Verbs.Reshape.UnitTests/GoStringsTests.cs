namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class GoStringsTests
{
    [TestMethod]
    [DataRow("a;b;", ";", "a|b|")]
    [DataRow("", ";", "")]
    [DataRow("ab\u00e9", "", "a|b|\u00e9")]
    public void Split_Text_SplitsAsGo(string text, string separator, string expected)
    {
        string[] pieces = GoStrings.Split(text, separator);

        Assert.AreEqual(expected, string.Join('|', pieces));
    }

    [TestMethod]
    public void Split_EmptyWithEmptySeparator_GivesNothing()
    {
        string[] pieces = GoStrings.Split(string.Empty, string.Empty);

        Assert.IsEmpty(pieces);
    }

    [TestMethod]
    public void SplitNonEmpty_Empty_GivesNothing()
    {
        string[] pieces = GoStrings.SplitNonEmpty(string.Empty, ";");

        Assert.IsEmpty(pieces);
    }

    [TestMethod]
    public void SplitNonEmpty_Text_Splits()
    {
        string[] pieces = GoStrings.SplitNonEmpty("a;", ";");

        Assert.HasCount(2, pieces);
    }

    [TestMethod]
    [DataRow("a:1:2", ":", "a", "1:2")]
    [DataRow("abc", "", "a", "bc")]
    [DataRow("k==v", "==", "k", "v")]
    public void SplitPair_WithSeparator_SplitsAtTheFirst(string text, string separator, string key, string value)
    {
        (string Key, string Value)? pair = GoStrings.SplitPair(text, separator);

        Assert.AreEqual((key, value), pair);
    }

    [TestMethod]
    [DataRow("abc", ":")]
    [DataRow("a", "")]
    [DataRow("", "")]
    public void SplitPair_WithoutSeparator_GivesNull(string text, string separator)
    {
        (string Key, string Value)? pair = GoStrings.SplitPair(text, separator);

        Assert.IsNull(pair);
    }
}
