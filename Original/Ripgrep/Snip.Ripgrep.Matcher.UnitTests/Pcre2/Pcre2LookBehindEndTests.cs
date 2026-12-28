namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2LookBehindEndTests
{
    [TestMethod]
    [DataRow("", "(?<=a?$)b", "abc", "<b>")]
    [DataRow("", "(?<=a?\\b)b", "abc", "<b>")]
    [DataRow("", "(?<=a?\\B)b", "abc", "")]
    [DataRow("", "(?<=a?\\z)b", "abc", "<b>")]
    [DataRow("", "(?<=a?\\Z)b", "abc", "<b>")]
    [DataRow("", "(?<=x?(?!b))b", "abc", "<b>")]
    [DataRow("", "(?<=(?=b)|xx?)b", "abc", "")]
    [DataRow("", "(?<=a?(?<=a(?=b)))b", "abc", "")]
    [DataRow("", "(?<!x?(?=b))b", "abc", "<b>")]
    [DataRow("", "(?<=(?(?=b)a|bb))b", "abc", "")]
    [DataRow("", "(?<=(?=ab)a?)b", "abc", "")]
    [DataRow("", "(?<=(?=a*)a?b)c", "abc", "<c>")]
    [DataRow("", "(?<=a?(?:\\b)?)b", "abc", "<b>")]
    [DataRow("", "(?<=x?(?(?=a)a|c))b", "abc", "<b>")]
    public void IsSeenIn_SeveralLengthsAndASightOfTheEnd_MatchesWhatRgMatches(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?<=a\\b)b", "abcdef", "")]
    [DataRow("", "(?<=a(?=b))b", "abcdef", "<b>")]
    [DataRow("", "(?<=(?=b)|x)b", "abcdef", "<b>")]
    [DataRow("", "(?<=\\ba?b)c", "abcdef", "<c>")]
    [DataRow("", "(?<=\\Aa?)b", "abcdef", "<b>")]
    [DataRow("", "(?<=(?=a)a?bcd)e", "abcdef", "<e>")]
    [DataRow("", "(?<=(?<=a)b?)c", "abcdef", "<c>")]
    [DataRow("", "(?<=^a?b)c", "abcdef", "<c>")]
    [DataRow("", "(?<=x?(?(?<!a)a|c))b", "abcdef", "<b>")]
    [DataRow("", "(?<=(a)x?(?(1)b|c))c", "abcdef", "<c>")]
    public void IsSeenIn_OneLengthOrNoSightOfTheEnd_IsSearched(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
