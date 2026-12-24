namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2CharactersTests
{
    [TestMethod]
    [DataRow("", "[[:alpha:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><\u00E9><\u01C5><\uFF21>")]
    [DataRow("", "[[:^alpha:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<_><0><9>< ><.><\u00B2><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:lower:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><\u00E9>")]
    [DataRow("", "[[:^lower:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<Z><_><0><9>< ><.><\u00B2><\u01C5><\uFF21><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:upper:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<Z><\uFF21>")]
    [DataRow("", "[[:^upper:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><_><0><9>< ><.><\u00E9><\u00B2><\u01C5><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:alnum:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><0><9><\u00E9><\u00B2><\u01C5><\uFF21>")]
    [DataRow("", "[[:^alnum:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<_>< ><.><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:ascii:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9>< ><.><+>")]
    [DataRow("", "[[:^ascii:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<\u00E9><\u00B2><\u01C5><\uFF21><\u00A0><\uD83D\uDE00>")]
    [DataRow("", "[[:blank:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "< ><\u00A0>")]
    [DataRow("", "[[:^blank:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9><.><\u00E9><\u00B2><\u01C5><\uFF21><+><\uD83D\uDE00>")]
    [DataRow("", "[[:cntrl:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "")]
    [DataRow("", "[[:^cntrl:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9>< ><.><\u00E9><\u00B2><\u01C5><\uFF21><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:digit:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<0><9>")]
    [DataRow("", "[[:^digit:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_>< ><.><\u00E9><\u00B2><\u01C5><\uFF21><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:graph:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9><.><\u00E9><\u00B2><\u01C5><\uFF21><+><\uD83D\uDE00>")]
    [DataRow("", "[[:^graph:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "< ><\u00A0>")]
    [DataRow("", "[[:print:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9>< ><.><\u00E9><\u00B2><\u01C5><\uFF21><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:^print:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "")]
    [DataRow("", "[[:punct:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<_><.><+>")]
    [DataRow("", "[[:^punct:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><0><9>< ><\u00E9><\u00B2><\u01C5><\uFF21><\u00A0><\uD83D\uDE00>")]
    [DataRow("", "[[:space:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "< ><\u00A0>")]
    [DataRow("", "[[:^space:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9><.><\u00E9><\u00B2><\u01C5><\uFF21><+><\uD83D\uDE00>")]
    [DataRow("", "[[:word:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><Z><_><0><9><\u00E9><\u00B2><\u01C5><\uFF21>")]
    [DataRow("", "[[:^word:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "< ><.><\u00A0><+><\uD83D\uDE00>")]
    [DataRow("", "[[:xdigit:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<a><0><9><\uFF21>")]
    [DataRow("", "[[:^xdigit:]]", "aZ_09 .\u00E9\u00B2\u01C5\uFF21\u00A0+\uD83D\uDE00", "<Z><_>< ><.><\u00E9><\u00B2><\u01C5><\u00A0><+><\uD83D\uDE00>")]
    public void Named_PosixClass_MatchesWhatRgMatches(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode", "[[:alpha:]]", "aZ_09 .+", "<a><Z>")]
    [DataRow("--no-unicode", "[[:lower:]]", "aZ_09 .+", "<a>")]
    [DataRow("--no-unicode", "[[:upper:]]", "aZ_09 .+", "<Z>")]
    [DataRow("--no-unicode", "[[:alnum:]]", "aZ_09 .+", "<a><Z><0><9>")]
    [DataRow("--no-unicode", "[[:ascii:]]", "aZ_09 .+", "<a><Z><_><0><9>< ><.><+>")]
    [DataRow("--no-unicode", "[[:blank:]]", "aZ_09 .+", "< >")]
    [DataRow("--no-unicode", "[[:cntrl:]]", "aZ_09 .+", "")]
    [DataRow("--no-unicode", "[[:digit:]]", "aZ_09 .+", "<0><9>")]
    [DataRow("--no-unicode", "[[:graph:]]", "aZ_09 .+", "<a><Z><_><0><9><.><+>")]
    [DataRow("--no-unicode", "[[:print:]]", "aZ_09 .+", "<a><Z><_><0><9>< ><.><+>")]
    [DataRow("--no-unicode", "[[:punct:]]", "aZ_09 .+", "<_><.><+>")]
    [DataRow("--no-unicode", "[[:space:]]", "aZ_09 .+", "< >")]
    [DataRow("--no-unicode", "[[:word:]]", "aZ_09 .+", "<a><Z><_><0><9>")]
    [DataRow("--no-unicode", "[[:xdigit:]]", "aZ_09 .+", "<a><0><9>")]
    public void Named_PosixClassWithoutUnicode_IsAscii(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-i", "k", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<k><K><\u212A>")]
    [DataRow("-i", "S", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<s><S><\u017F>")]
    [DataRow("-i", "\u00C9", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<\u00E9><\u00C9>")]
    [DataRow("-i", "\u019B", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<\u019B><\uA7DC>")]
    [DataRow("-i", "\uA7CB", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<\u0264><\uA7CB>")]
    [DataRow("-i", "[k-s]", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<k><K><\u212A><s><S><\u017F>")]
    [DataRow("-i", "[^k]", "kK\u212AsS\u017F\u00E9\u00C9\u019B\uA7DC\u0264\uA7CB", "<s><S><\u017F><\u00E9><\u00C9><\u019B><\uA7DC><\u0264><\uA7CB>")]
    [DataRow("-i", "1", "kK1.", "<1>")]
    [DataRow("-i", "[.]", "kK1.", "<.>")]
    [DataRow("-i", "[1-3]", "kK1.", "<1>")]
    public void Literal_IgnoreCase_MatchesEveryCaseOfIt(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode -i", "k", "kKsSaA", "<k><K>")]
    [DataRow("--no-unicode -i", "[R-T]", "kKsSaA", "<s><S>")]
    [DataRow("--no-unicode -i", "[^k]", "kKsSaA", "<s><S><a><A>")]
    [DataRow("--no-unicode -i", "1", "kKsSaA1 .", "<1>")]
    [DataRow("--no-unicode -i", "[1-3]", "kKsSaA1 .", "<1>")]
    [DataRow("--no-unicode -i", "[[:upper:]]+", "kKsSaA1 .", "<kKsSaA>")]
    [DataRow("--no-unicode -i", "[[:lower:]]+", "kKsSaA1 .", "<kKsSaA>")]
    [DataRow("--no-unicode -i", "[^[:upper:]]", "kKsSaA1 .", "<1>< ><.>")]
    [DataRow("--no-unicode -i", "\u00E9", "a\u00E9", "<\u00E9>")]
    [DataRow("--no-unicode -i", "\u00C9", "a\u00E9", "")]
    [DataRow("--no-unicode -i", "\uD800\uDC41", "a\u00E9", "")]
    public void Literal_IgnoreCaseWithoutUnicode_FoldsOnlyAscii(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("-i", "s", "s S \u017F k K \u212A", "<s><S><\u017F>")]
    [DataRow("-i", "\u017F", "s S \u017F k K \u212A", "<s><S><\u017F>")]
    [DataRow("-i", "[a-z]", "s S \u017F k K \u212A", "<s><S><\u017F><k><K><\u212A>")]
    [DataRow("-i", "k", "s S \u017F k K \u212A", "<k><K><\u212A>")]
    public void Fold_LongS_IsAnS(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
