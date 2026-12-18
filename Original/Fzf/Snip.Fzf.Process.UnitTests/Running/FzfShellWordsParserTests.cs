namespace Snip.Fzf.Process.Running;

/// <summary>go-shellwords' <c>Parse</c> as fzf 0.76.0 calls it for <c>--with-shell</c> on Unix.</summary>
[TestClass]
public sealed class FzfShellWordsParserTests
{
    [TestMethod]
    [DataRow("", new string[0])]
    [DataRow(" \t\r\n", new string[0])]
    [DataRow("  bash  -c ", new[] { "bash", "-c" })]
    [DataRow("a 'b c' \"d e\"", new[] { "a", "b c", "d e" })]
    [DataRow("a'b'c\"d\"e", new[] { "abcde" })]
    [DataRow("'' \"\"", new[] { "", "" })]
    [DataRow("'a\\b'", new[] { "a\\b" })]
    [DataRow("\"a\\\"b\\\\c\"", new[] { "a\"b\\c" })]
    [DataRow("a\\ b \\t\\n\\x", new[] { "a b", "\t\nx" })]
    [DataRow("\"it's\" 'say \"hi\"'", new[] { "it's", "say \"hi\"" })]
    [DataRow("'a;b' \"c|d\" e\\&f", new[] { "a;b", "c|d", "e&f" })]
    [DataRow("a;b c", new[] { "a" })]
    [DataRow("a &b", new[] { "a" })]
    [DataRow("a|b", new[] { "a" })]
    [DataRow("a <b", new[] { "a" })]
    [DataRow("a >b", new[] { "a" })]
    [DataRow("a b>c", new[] { "a", "b" })]
    [DataRow("a 2>c", new[] { "a" })]
    [DataRow("a b2>c", new[] { "a", "b2" })]
    [DataRow("a $(b c) d", new[] { "a", "$(b c)", "d" })]
    [DataRow("a `b c` d", new[] { "a", "`b c`", "d" })]
    [DataRow("a `b;c` d", new[] { "a", "`b;c`", "d" })]
    [DataRow("'(' \"(\" \\(", new[] { "(", "(", "(" })]
    [DataRow("`(`", new[] { "`(`" })]
    [DataRow("'`' \"`\"", new[] { "`", "`" })]
    [DataRow("\"$(\" ')'", new[] { "$(", ")" })]
    [DataRow("`)`", new[] { "`)`" })]
    [DataRow("$('a')", new[] { "$('a')" })]
    [DataRow("#a b", new[] { "#a", "b" })]
    public void Parse_ValidLine_ReturnsWords(string line, string[] expected)
    {
        IReadOnlyList<string>? words = FzfShellWordsParser.Parse(line);

        Assert.IsNotNull(words);
        CollectionAssert.AreEqual(expected, words.ToArray());
    }

    [TestMethod]
    [DataRow("'a")]
    [DataRow("\"a")]
    [DataRow("a\\")]
    [DataRow("`a")]
    [DataRow("a)")]
    [DataRow("a (b)")]
    [DataRow("$($(a))")]
    [DataRow("$(a")]
    [DataRow("$(\"a)\")")]
    public void Parse_InvalidLine_ReturnsNull(string line)
    {
        Assert.IsNull(FzfShellWordsParser.Parse(line));
    }
}
