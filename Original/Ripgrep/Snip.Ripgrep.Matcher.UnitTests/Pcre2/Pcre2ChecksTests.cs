namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2ChecksTests
{
    [TestMethod]
    [DataRow("", "(a?)+?b", "ab", "!8: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(?:a?)+?(b)", "ab", "!10: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(?:a?)+?b", "ab", "!10: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(a?)??b", "ab", "<ab>")]
    [DataRow("", "(a)+?b", "ab", "<ab>")]
    [DataRow("", "(a?){2}?b", "ab", "!10: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(a?)+b", "ab", "<ab>")]
    [DataRow("", "(?U)(a?)+b", "ab", "!12: snip search does not support a lazy repetition of what can match no text")]
    public void Run_LazyRepetitionOfNothing_IsRefusedBesideACapture(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode", "\u00E9+a", "ab", "!6: snip search does not support a repeated character past 7F with --no-unicode")]
    [DataRow("--no-unicode", "\u00E9", "ab", "")]
    [DataRow("--no-unicode", "a+", "ab", "<a>")]
    [DataRow("--no-unicode", "[\u00E9]", "ab", "!6: snip search does not support a character past 7F in a class with --no-unicode")]
    [DataRow("--no-unicode", "\\x{e9}", "ab", "!9: snip search does not support a byte past 7F with --no-unicode")]
    [DataRow("--no-unicode", "[^a]+", "ab", "<b>")]
    [DataRow("--no-unicode", "\\W+", "ab", "")]
    public void Run_RepeatedByte_IsRefusedWithoutUnicode(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?<=a+)\\1", "a", "!3: length of lookbehind assertion is not limited")]
    [DataRow("", "\\2(?(3)a)", "a", "!4: reference to non-existent subpattern")]
    [DataRow("", "(a)(?(1)a|b|c)\\9", "a", "!18: reference to non-existent subpattern")]
    [DataRow("", "(?<=a+)(", "a", "!12: missing closing parenthesis")]
    [DataRow("", "(?P<n>a)(?P=n)(?(?=a)b|c|d)", "a", "!15: conditional subpattern contains more than two branches")]
    [DataRow("", "(?<=(?<=a)b)c", "a", "")]
    [DataRow("", "(?<=(?<=a+)b)c", "a", "!7: length of lookbehind assertion is not limited")]
    [DataRow("", "(?<=(?<=(?<=a)b)c)d", "a", "")]
    public void Run_SeveralFaults_ReportsTheFirstOfPcre2(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?:a?)+?b", "ab", "!10: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(?:\\B)+?b", "ab", "!10: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(a)\\1??b", "aab", "<aab>")]
    [DataRow("", "(a)(?(1)|b)+?b", "aab", "!15: snip search does not support a lazy repetition of what can match no text")]
    [DataRow("", "(a)(?:b|)??", "aab", "<a><a>")]
    public void AddRepetition_LazyOfNothingWithoutCaptures_IsRefused(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
