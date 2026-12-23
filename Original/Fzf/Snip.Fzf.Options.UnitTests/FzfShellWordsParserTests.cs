namespace Snip.Fzf.Options;

/// <summary>go-shellwords' <c>Parse</c> as fzf 0.76.0 calls it for <c>--with-shell</c> on Unix and for its default options.</summary>
[TestClass]
public sealed class FzfShellWordsParserTests
{
    /// <summary>
    /// Each row was measured with fzf 0.76.0 (96b2a980) on Windows 11 and on Linux (WSL 2), with the same answers:
    /// <c>printf 'zz\n' | FZF_DEFAULT_OPTS="--print-query -f LINE" fzf</c> prints the first word as the query,
    /// and names a second word in <c>$FZF_DEFAULT_OPTS: unknown option: WORD</c>.
    /// </summary>
    [TestMethod]
    [DataRow("a;b --nope", new[] { "a" })]
    [DataRow("a ;b --nope", new[] { "a" })]
    [DataRow("a&b --nope", new[] { "a" })]
    [DataRow("a|b --nope", new[] { "a" })]
    [DataRow("a<b --nope", new[] { "a" })]
    [DataRow("a>b --nope", new[] { "a" })]
    [DataRow("2>b --nope", new string[0])]
    [DataRow("a\t--nope", new[] { "a", "--nope" })]
    [DataRow("a\n--nope", new[] { "a", "--nope" })]
    [DataRow("a\r--nope", new[] { "a", "--nope" })]
    [DataRow("a\v--nope", new[] { "a\v--nope" })]
    [DataRow("a\u00A0--nope", new[] { "a\u00A0--nope" })]
    [DataRow("'a\tb'", new[] { "a\tb" })]
    [DataRow("\"a\nb\"", new[] { "a\nb" })]
    [DataRow("$(b c)", new[] { "$(b c)" })]
    [DataRow("x$(b;c)d", new[] { "x$(b;c)d" })]
    [DataRow("\"(\" --nope", new[] { "(", "--nope" })]
    [DataRow("'a b'c\"d e\"", new[] { "a bcd e" })]
    [DataRow("''", new[] { "" })]
    [DataRow("'a;b' --nope", new[] { "a;b", "--nope" })]
    [DataRow("\\;\\&\\|\\<\\> --nope", new[] { ";&|<>", "--nope" })]
    [DataRow("a\\ b", new[] { "a b" })]
    [DataRow("\\t\\n\\x", new[] { "\t\nx" })]
    [DataRow("'a\\tb'", new[] { "a\\tb" })]
    [DataRow("\"a\\tb\\\"c\\\\\"", new[] { "a\tb\"c\\" })]
    [DataRow("a\\\nb", new[] { "a\nb" })]
    [DataRow("a # b", new[] { "a" })]
    [DataRow("a#b", new[] { "a#b" })]
    [DataRow("a \"#b\"", new[] { "a", "#b" })]
    [DataRow("a '#b'", new[] { "a", "#b" })]
    [DataRow("a # x 'y\n--nope", new[] { "a", "--nope" })]
    [DataRow("a #c;d\n--nope", new[] { "a", "--nope" })]
    [DataRow("\\#b", new[] { "#b" })]
    [DataRow("#b", new string[0])]
    [DataRow("''#c\nb", new[] { "b" })]
    public void Parse_DefaultOptionsLine_ReturnsTheWordsFzfReads(string line, string[] expected)
    {
        IReadOnlyList<string>? words = FzfShellWordsParser.Parse(line, skipsComments: true);

        Assert.IsNotNull(words);
        CollectionAssert.AreEqual(expected, words.ToArray());
    }

    /// <summary>fzf 0.76.0 answers each row, measured the same way, with <c>$FZF_DEFAULT_OPTS: invalid command line string</c>.</summary>
    [TestMethod]
    [DataRow("a(b")]
    [DataRow("(b")]
    [DataRow("a)b")]
    [DataRow("$(b")]
    [DataRow("`b")]
    [DataRow("'a")]
    [DataRow("\"a")]
    [DataRow("a\\")]
    public void Parse_DefaultOptionsLineFzfRefuses_ReturnsNull(string line) =>
        Assert.IsNull(FzfShellWordsParser.Parse(line, skipsComments: true));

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
    public void Parse_ValidShellLine_ReturnsWords(string line, string[] expected)
    {
        IReadOnlyList<string>? words = FzfShellWordsParser.Parse(line, skipsComments: false);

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
    public void Parse_InvalidShellLine_ReturnsNull(string line)
    {
        Assert.IsNull(FzfShellWordsParser.Parse(line, skipsComments: false));
    }
}
