namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2ExpressionsTests
{
    [TestMethod]
    [DataRow("-w", "foo", "foo foobar", "<foo>")]
    [DataRow("-w", "fo", "foo foobar", "")]
    [DataRow("-w", "fo|foo", "foo foobar", "<foo>")]
    [DataRow("-w", "", "foo foobar", "")]
    [DataRow("-x", "foo", "foo", "<foo>")]
    [DataRow("-x", "fo", "foo", "")]
    [DataRow("-x", "fo|foo", "foo", "<foo>")]
    [DataRow("-x -w", "foo", "foo", "<foo>")]
    [DataRow("-x -w", "o", "foo", "")]
    public void For_WholeWordsAndLines_AreWrappedAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-w", "(", "a", "!22: missing closing parenthesis")]
    [DataRow("-w", "\\i", "a", "!14: unrecognized character follows \\")]
    [DataRow("-x", "(", "a", "!21: missing closing parenthesis")]
    [DataRow("-x", "\\i", "a", "!13: unrecognized character follows \\")]
    [DataRow("-x", "\u00E9[z-a]", "a", "!17: range out of order in character class")]
    public void For_FaultWithWrapping_CountsIt(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-S", "a", "aA\u00E9\u00C9 1", "<a><A>")]
    [DataRow("-S", "A", "aA\u00E9\u00C9 1", "<A>")]
    [DataRow("-S", "\\Wa", "aA\u00E9\u00C9 1", "")]
    [DataRow("-S", "\\x{41}", "aA\u00E9\u00C9 1", "<a><A>")]
    [DataRow("-S", "(?P<n>a)", "aA\u00E9\u00C9 1", "<a>")]
    [DataRow("-S", "\u00C9", "aA\u00E9\u00C9 1", "<\u00C9>")]
    [DataRow("-S", "\u00E9", "aA\u00E9\u00C9 1", "<\u00E9><\u00C9>")]
    [DataRow("-S", "[[:upper:]]", "aA\u00E9\u00C9 1", "<A><\u00C9>")]
    [DataRow("-S", "\\\\A|a", "aA\u00E9\u00C9 1", "<a>")]
    public void For_SmartCase_HeedsCaseWithAnUppercaseLetter(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-F", "a.b", "a.b (x) [ \\E", "<a.b>")]
    [DataRow("-F", "(x)", "a.b (x) [ \\E", "<(x)>")]
    [DataRow("-F", "[", "a.b (x) [ \\E", "<[>")]
    [DataRow("-F", "\\E", "a.b (x) [ \\E", "<\\E>")]
    [DataRow("-F", "\\Qa", "a.b (x) [ \\E", "")]
    [DataRow("-F", ".", "a.b (x) [ \\E", "<.>")]
    public void For_FixedStrings_MatchesThemAsTheyAre(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-U", "b\\nc", "ab\ncd\n", "<b\nc>")]
    [DataRow("-U", "b$", "ab\ncd\n", "<b>")]
    [DataRow("-U", "^c", "ab\ncd\n", "<c>")]
    [DataRow("-U", "b.c", "ab\ncd\n", "")]
    [DataRow("-U", "(?s)b.c", "ab\ncd\n", "<b\nc>")]
    [DataRow("-U", "d\\Z", "ab\ncd\n", "<d>")]
    [DataRow("-U", "d\\z", "ab\ncd\n", "")]
    [DataRow("-U", "^.", "ab\ncd\n", "<a><c>")]
    [DataRow("-U", "b\\Rc", "ab\ncd\n", "<b\nc>")]
    [DataRow("-U", "(?-m)^c", "ab\ncd\n", "")]
    [DataRow("-U", "(?-m)d$", "ab\ncd\n", "<d>")]
    [DataRow("-U", "[^x]c", "ab\ncd\n", "<\nc>")]
    [DataRow("-U --multiline-dotall", "b.c", "ab\ncd\n", "<b\nc>")]
    [DataRow("-U --multiline-dotall", "b\\Nc", "ab\ncd\n", "")]
    [DataRow("-U --multiline-dotall", "(?-s)b.c", "ab\ncd\n", "")]
    public void For_SeveralLines_FollowsTheOptions(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--crlf -U", "b$", "ab\r\ncd\r\n", "<b>")]
    [DataRow("--crlf -U", "^c", "ab\r\ncd\r\n", "<c>")]
    [DataRow("--crlf -U", "b.", "ab\r\ncd\r\n", "")]
    [DataRow("--crlf -U", "(?s)b..c", "ab\r\ncd\r\n", "<b\r\nc>")]
    [DataRow("--crlf -U", "d\\Z", "ab\r\ncd\r\n", "<d>")]
    [DataRow("--crlf -U", "(?-m)d$", "ab\r\ncd\r\n", "<d>")]
    [DataRow("--crlf -U", "b\\R", "ab\r\ncd\r\n", "<b\r\n>")]
    [DataRow("--crlf -U", "\\r$", "ab\r\ncd\r\n", "<\r><\r>")]
    [DataRow("--crlf -U", "(?-m)^a", "ab\r\ncd\r\n", "<a>")]
    [DataRow("--crlf -U", "(?m)c$", "ab\r\ncd\r\n", "")]
    public void For_Crlf_EndsLinesAtEither(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", ".", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><a><\uD835\uDCB3>")]
    [DataRow("", ".a", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00a>")]
    [DataRow("", "[^a]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><\uD835\uDCB3>")]
    [DataRow("", "\\W", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "\\pL", "\uD83D\uDE00a\uD835\uDCB3", "<a><\uD835\uDCB3>")]
    [DataRow("", "\uD83D\uDE00", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "[\uD83D\uDE00]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "[\uD83D\uDE00-\uD83D\uDE4F]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "[\\x{10000}-\\x{10FFFF}]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><\uD835\uDCB3>")]
    [DataRow("", "\\X?a", "\uD83D\uDE00a\uD835\uDCB3", "!3: snip search does not support \\X")]
    [DataRow("", "a.$", "\uD83D\uDE00a\uD835\uDCB3", "<a\uD835\uDCB3>")]
    [DataRow("", "(?<=\uD83D\uDE00)a", "\uD83D\uDE00a\uD835\uDCB3", "<a>")]
    [DataRow("", "(?<=.)a", "\uD83D\uDE00a\uD835\uDCB3", "<a>")]
    [DataRow("", "\\p{So}", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "[^\uD83D\uDE00]", "\uD83D\uDE00a\uD835\uDCB3", "<a><\uD835\uDCB3>")]
    [DataRow("", "(?<!.)a", "\uD83D\uDE00a\uD835\uDCB3", "")]
    [DataRow("", "[\\x{1D400}-\\x{1FFFF}]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><\uD835\uDCB3>")]
    [DataRow("", "\\p{Lu}", "\uD83D\uDE00a\uD835\uDCB3", "<\uD835\uDCB3>")]
    [DataRow("", "\uD83D\uDE00+", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00>")]
    [DataRow("", "(?s).", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><a><\uD835\uDCB3>")]
    [DataRow("", "[[:graph:]]", "\uD83D\uDE00a\uD835\uDCB3", "<\uD83D\uDE00><a><\uD835\uDCB3>")]
    public void For_Supplementary_CountsAsOneCharacter(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
