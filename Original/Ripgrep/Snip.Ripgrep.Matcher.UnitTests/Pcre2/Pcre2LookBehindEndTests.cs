namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2LookBehindEndTests
{
    [TestMethod]
    [DataRow("", "(?<=a?$)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?\\b)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?\\B)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?\\z)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?\\Z)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=x?(?!b))b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=(?=b)|xx?)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?(?<=a(?=b)))b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<!x?(?=b))b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=(?(?=b)a|bb))b", "abc", "!3: snip search does not support a look-behind this varied in length with a group, a condition or \\R in it")]
    [DataRow("", "(?<=(?=ab)a?)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=(?=a*)a?b)c", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=a?(?:\\b)?)b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=x?(?(?=a)a|c))b", "abc", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    public void IsSeenIn_SeveralLengthsAndASightOfTheEnd_IsRefused(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?<=a\\b)b", "abcdef", "")]
    [DataRow("", "(?<=a(?=b))b", "abcdef", "<b>")]
    [DataRow("", "(?<=(?=b)|x)b", "abcdef", "<b>")]
    [DataRow("", "(?<=\\ba?b)c", "abcdef", "<c>")]
    [DataRow("", "(?<=\\Aa?)b", "abcdef", "<b>")]
    [DataRow("", "(?<=(?=a)a?bcd)e", "abcdef", "!3: snip search does not support a look-behind of several lengths that looks at the text after it, as with \\b, $ or a look-ahead")]
    [DataRow("", "(?<=(?<=a)b?)c", "abcdef", "<c>")]
    [DataRow("", "(?<=^a?b)c", "abcdef", "<c>")]
    [DataRow("", "(?<=x?(?(?<!a)a|c))b", "abcdef", "<b>")]
    [DataRow("", "(?<=(a)x?(?(1)b|c))c", "abcdef", "<c>")]
    public void IsSeenIn_OneLengthOrNoSightOfTheEnd_IsSearched(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
