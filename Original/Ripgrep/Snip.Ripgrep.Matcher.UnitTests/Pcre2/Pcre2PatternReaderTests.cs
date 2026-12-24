namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2PatternReaderTests
{
    [TestMethod]
    [DataRow("", "\\Qa.b\\E", "a.b a+b #c Qa\\E", "<a.b>")]
    [DataRow("", "\\Qa.b", "a.b a+b #c Qa\\E", "!9: missing closing parenthesis")]
    [DataRow("", "\\Qa+\\E", "a.b a+b #c Qa\\E", "<a+>")]
    [DataRow("", "\\Qa\\E+", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", "a\\Q\\E+b", "a.b a+b #c Qa\\E", "")]
    [DataRow("", "\\Q\\\\E\\E", "a.b a+b #c Qa\\E", "<\\>")]
    [DataRow("", "\\Q\\", "a.b a+b #c Qa\\E", "!7: missing closing parenthesis")]
    [DataRow("", "\\E", "a.b a+b #c Qa\\E", "<><><><><><><><><><><><><><><><>")]
    [DataRow("", "a\\E+", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", "\\Q\\E", "a.b a+b #c Qa\\E", "<><><><><><><><><><><><><><><><>")]
    [DataRow("", "a(?#x)b", "a.b a+b #c Qa\\E", "")]
    [DataRow("", "a(?#x)+", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", ".", "a.b a+b #c Qa\\E", "<a><.><b>< ><a><+><b>< ><#><c>< ><Q><a><\\><E>")]
    [DataRow("", "a|b", "a.b a+b #c Qa\\E", "<a><b><a><b><a>")]
    [DataRow("", "|a", "a.b a+b #c Qa\\E", "<><><><><><><><><><><><><><><><>")]
    [DataRow("", "(?x)a \\+ b", "a.b a+b #c Qa\\E", "<a+b>")]
    [DataRow("", "(?x)\\#c", "a.b a+b #c Qa\\E", "<#c>")]
    [DataRow("", "(?x)a # x", "a.b a+b #c Qa\\E", "!13: missing closing parenthesis")]
    [DataRow("", "(?x)a\\ ", "a.b a+b #c Qa\\E", "")]
    [DataRow("", "(?x)a  +", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", "(?x) \\# c", "a.b a+b #c Qa\\E", "<#c>")]
    [DataRow("", "\\Qa", "a.b a+b #c Qa\\E", "!7: missing closing parenthesis")]
    [DataRow("", "a\\Eb", "a.b a+b #c Qa\\E", "")]
    [DataRow("", "\\Q(\\E|b", "a.b a+b #c Qa\\E", "<b><b>")]
    [DataRow("", "\\Q[:x:]\\E|b", "a.b a+b #c Qa\\E", "<b><b>")]
    [DataRow("", "a+(?#x)?", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", "a+(?#x)+b", "a.b a+b #c Qa\\E", "")]
    [DataRow("", "(?x)a+ +", "a.b a+b #c Qa\\E", "<a><a><a>")]
    [DataRow("", "(?x)a {1}", "a.b a+b #c Qa\\E", "<a><a><a>")]
    public void Read_Text_MatchesAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?x)a # x\nb", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a#\r\nb", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u0085b", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u200Eb\u2028", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u200Fb", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u2029b", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u000Bb", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a\u00A0b", "ab\u0085", "")]
    [DataRow("", "(?x)a\u000Eb", "ab\u0085", "")]
    [DataRow("", "(?x)a#", "ab\u0085", "!10: missing closing parenthesis")]
    [DataRow("", "(?x)a\u0080b", "ab\u0085", "")]
    [DataRow("", "(?x)a\u2010b", "ab\u0085", "")]
    [DataRow("", "(?x)a\u2030b", "ab\u0085", "")]
    [DataRow("", "(?x)a\u2028b", "ab\u0085", "<ab>")]
    [DataRow("", "(?x)a!b", "ab\u0085", "")]
    public void Read_ExtendedAcrossLines_EndsCommentsAtLineFeeds(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--crlf", "(?x)a # x\rb", "ab", "<ab>")]
    [DataRow("--crlf", "(?x)a # x\nb", "ab", "<ab>")]
    public void Read_ExtendedWithCrlf_EndsCommentsAtCarriageReturns(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-r", "^(f)", "foo bar_ Foo", "<f|f||>")]
    [DataRow("-r", "(o)$", "foo bar_ Foo", "<o|o||>")]
    [DataRow("-r", "\\A(.)", "foo bar_ Foo", "<f|f||>")]
    [DataRow("-r", "(.)\\z", "foo bar_ Foo", "<o|o||>")]
    [DataRow("-r", "(.)\\Z", "foo bar_ Foo", "<o|o||>")]
    [DataRow("-r", "\\G(.)o", "foo bar_ Foo", "<fo|f||>")]
    [DataRow("-r", "\\bb", "foo bar_ Foo", "<b|||>")]
    [DataRow("-r", "\\Bo", "foo bar_ Foo", "<o|||><o|||><o|||><o|||>")]
    [DataRow("-r", "\\b(\\w)", "foo bar_ Foo", "<f|f||><b|b||><F|F||>")]
    [DataRow("-r", "(\\w)\\b", "foo bar_ Foo", "<o|o||><_|_||><o|o||>")]
    [DataRow("-r", "(?i)\\bf", "foo bar_ Foo", "<f|||><F|||>")]
    [DataRow("-r", "(?i)(?-i:F)", "foo bar_ Foo", "<F|||>")]
    public void Read_Positions_MatchAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "\\b\\w", "a\u200Db \u00E91", "<a><b><\u00E9>")]
    [DataRow("", "\\Bb", "a\u200Db \u00E91", "")]
    [DataRow("", "\\w\\b", "a\u200Db \u00E91", "<a><b><1>")]
    [DataRow("", "\\b1", "a\u200Db \u00E91", "")]
    public void Read_WordBoundary_CountsWhatWCounts(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode", "\\bb", "a b_", "<b>")]
    [DataRow("--no-unicode", "\\w\\b", "a b_", "<a><_>")]
    [DataRow("--no-unicode", "\\B_", "a b_", "<_>")]
    public void Read_WordBoundaryWithoutUnicode_CountsAscii(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode", "(?x)a b", "ab\u0085", "<ab>")]
    [DataRow("--no-unicode", "(?x)a\u0085b", "ab\u0085", "")]
    public void Read_ExtendedWithoutUnicode_SkipsAsciiSpace(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-U", "a\\R", "a\nb\u0085c\u2028d\r\ne", "<a\n>")]
    [DataRow("-U", "\\Rc", "a\nb\u0085c\u2028d\r\ne", "<\u0085c>")]
    [DataRow("-U", "\\Rd", "a\nb\u0085c\u2028d\r\ne", "<\u2028d>")]
    [DataRow("-U", "d\\R", "a\nb\u0085c\u2028d\r\ne", "<d\r\n>")]
    [DataRow("-U", "\\R{2}", "a\nb\u0085c\u2028d\r\ne", "")]
    [DataRow("-U --no-unicode", "\\R", "a\nb\r\nc\n", "<\n><\r\n><\n>")]
    public void Read_LineBreak_MatchesAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
