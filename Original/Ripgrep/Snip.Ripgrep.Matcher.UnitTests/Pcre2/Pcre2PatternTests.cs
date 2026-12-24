namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2PatternTests
{
    [TestMethod]
    [DataRow("", "[[:upper:]]+", "Ab CD", "<A><CD>")]
    [DataRow("", "[[:space:]]s", "a sa", "< s>")]
    [DataRow("", "\\Qa\\E", "a sa", "<a><a>")]
    [DataRow("", "(?P<n>a)(?P=n)", "a sa", "")]
    [DataRow("", "(?P<n>a)(?P<n>b)", "a sa", "!17: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    [DataRow("", "(?P<n>a)(?P=n)", "aa ab", "<aa>")]
    [DataRow("", "\\x{e9}", "\u00E91", "<\u00E9>")]
    [DataRow("", "\\pL", "\u00E91", "<\u00E9>")]
    public void Build_CommandLinesOfTheTask_GiveRgsOutput(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
