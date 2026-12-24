namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class ChildProcessCommandTests
{
    [TestMethod]
    public void ToRustDebugString_QuotesTheProgramAndEachArgument()
    {
        Assert.AreEqual("\"pre\" \"a b.txt\"", new ChildProcessCommand("pre", ["a b.txt"], null).ToRustDebugString());
    }
}
