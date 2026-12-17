namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class LiteralNewlineTests
{
    [TestMethod]
    [DataRow("a\\nb", true)]
    [DataRow("a\nb", true)]
    [DataRow("]\\n", true)]
    [DataRow("[\\n]", false)]
    [DataRow("\\\\n", false)]
    [DataRow("a\\", false)]
    public void Appears_Pattern_FindsALineFeedOutsideClasses(string pattern, bool expected)
    {
        bool appears = LiteralNewline.Appears(pattern);

        Assert.AreEqual(expected, appears);
    }
}
