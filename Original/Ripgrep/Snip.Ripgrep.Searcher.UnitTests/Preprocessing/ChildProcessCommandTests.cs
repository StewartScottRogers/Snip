namespace Snip.Ripgrep.Searcher.Preprocessing;

[TestClass]
public sealed class ChildProcessCommandTests
{
    [TestMethod]
    [DataRow("plain", "\"plain\"")]
    [DataRow("C:\\dir\\pre.bat", "\"C:\\\\dir\\\\pre.bat\"")]
    [DataRow("say \"hi\"", "\"say \\\"hi\\\"\"")]
    [DataRow("a\nb\rc\td\0e", "\"a\\nb\\rc\\td\\0e\"")]
    [DataRow("bell\u0007", "\"bell\\u{7}\"")]
    [DataRow("it's é", "\"it's é\"")]
    public void RustDebugQuoted_EscapesAsRustDoes(string text, string expected)
    {
        Assert.AreEqual(expected, ChildProcessCommand.RustDebugQuoted(text));
    }

    [TestMethod]
    public void ToRustDebugString_QuotesTheProgramAndEachArgument()
    {
        Assert.AreEqual("\"pre\" \"a b.txt\"", new ChildProcessCommand("pre", ["a b.txt"], null).ToRustDebugString());
    }
}
