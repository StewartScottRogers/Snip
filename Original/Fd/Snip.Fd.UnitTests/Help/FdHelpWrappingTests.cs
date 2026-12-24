namespace Snip.Fd.Help;

/// <summary>The wrapping rules one by one, each as fd 10.5.2's own help shows it at some width.</summary>
[TestClass]
public sealed class FdHelpWrappingTests
{
    [TestMethod]
    [DataRow("one two three", 7, "one two\nthree")]
    [DataRow("one two three", 6, "one\ntwo\nthree")]
    [DataRow("one two", 0, "one\ntwo")]
    [DataRow("Auto mode  is used", 12, "Auto mode\nis used")]
    [DataRow("  one two", 5, "  one\n  two")]
    [DataRow("  longer than it", 4, "  longer\n  than\n  it")]
    [DataRow("one\n\ntwo", 9, "one\n\ntwo")]
    [DataRow("one \ntwo", 4, "one \ntwo")]
    [DataRow("one \ntwo", 3, "one\n\ntwo")]
    [DataRow("  one \n  two", 5, "  one\n  \n  two")]
    public void Wrap_AtAWidth_BreaksAsFdDoes(string text, int width, string expected) =>
        Assert.AreEqual(expected, FdHelpWrapping.Wrap(text, width, indent: 0));

    [TestMethod]
    public void Wrap_WithAnIndent_IndentsEveryLineButTheFirst() =>
        Assert.AreEqual("one\n    two\n    \n    three", FdHelpWrapping.Wrap("one two\n\nthree", width: 3, indent: 4));

    [TestMethod]
    public void Wrap_LineOfSpacesPastTheWidth_KeepsOnlyTheBrokenLine() =>
        Assert.AreEqual("\n   \nx", FdHelpWrapping.Wrap("   \nx", width: 1, indent: 0));
}
