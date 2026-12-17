namespace Snip.Bat.Options;

[TestClass]
public sealed class BatShellWordsTests
{
    [TestMethod]
    [DataRow("a  b\tc", new[] { "a", "b", "c" })]
    [DataRow("'a b'\"c d\"e", new[] { "a bc de" })]
    [DataRow("a\\ b \\x", new[] { "a b", "x" })]
    [DataRow("\"a\\\"b\\$c\\`d\\\\e\\nf\"", new[] { "a\"b$c`d\\e\\nf" })]
    [DataRow("\"a\\\nb\"", new[] { "ab" })]
    [DataRow("a\\\nb \\\nc", new[] { "ab", "c" })]
    [DataRow("a # b\nc", new[] { "a", "c" })]
    [DataRow("a#b", new[] { "a#b" })]
    [DataRow("a'b'c", new[] { "abc" })]
    [DataRow("a\"b\"c", new[] { "abc" })]
    [DataRow("a\\", new[] { "a\\" })]
    [DataRow("\\", new[] { "\\" })]
    [DataRow("a ", new[] { "a" })]
    [DataRow("", new string[0])]
    public void TrySplit_ShellLine_GivesShellWordsCratesWords(string line, string[] expected)
    {
        bool split = BatShellWords.TrySplit(line, out List<string> words);

        Assert.IsTrue(split);
        CollectionAssert.AreEqual(expected, words);
    }

    [TestMethod]
    [DataRow("'a")]
    [DataRow("\"a")]
    [DataRow("\"a\\")]
    public void TrySplit_UnclosedQuote_Fails(string line)
    {
        bool split = BatShellWords.TrySplit(line, out _);

        Assert.IsFalse(split);
    }
}
