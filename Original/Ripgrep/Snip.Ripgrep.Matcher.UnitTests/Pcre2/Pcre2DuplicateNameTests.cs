namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Several groups of one name, after <c>(?J)</c>. What rg 16.0.0 gives, measured with it.</summary>
[TestClass]
public sealed class Pcre2DuplicateNameTests
{
    [TestMethod]
    [DataRow("", "(?J)(?<n>a)|(?<n>b)", "ab", "<a><b>")]
    [DataRow("", "(?J)(?:(?<n>a)|(?<n>b))\\k<n>", "aa bb ab ba", "<aa><bb>")]
    [DataRow("", "(?J)(?<n>a)?(?<n>b)?\\k<n>", "aa bb abb aba", "<aa><bb><bb><aba>")]
    [DataRow("", "(?J)(?<n>a)(?<n>b)\\k<n>", "aba abb", "<aba>")]
    [DataRow("", "(?J)(?<n>a)(?<n>b)\\g{n}", "aba abb", "<aba>")]
    [DataRow("", "(?J)(?<n>a)(?<n>b)(?P=n)", "aba abb", "<aba>")]
    [DataRow("", "(?J)(?<n>a)(?<n>b)(?&n)", "aba abb", "<aba>")]
    [DataRow("", "(?J)(?<n>a)?(?<n>b)?(?(<n>)x|y)", "ax bx x y ay", "<ax><bx><y><y>")]
    [DataRow("", "(?J)(?<n>a)?(?<n>b)?(?(n)x|y)", "ax bx x y ay", "<ax><bx><y><y>")]
    [DataRow("", "(?J)(?:(?<n>a)|(?<n>b))+?\\k<n>", "abb aba aab", "<bb><aba><aa>")]
    [DataRow("", "(?J)(?<n>q)(?<n>b(?(R&n)x|y))-(?2)", "qby-bx qby-by", "<qby-bx>")]
    [DataRow("", "(?J)(?:(?<n>a)|b(?<n>c))(?&n)", "aa bca bcc", "<aa><bca>")]
    [DataRow("", "(?<n>a)(?J)(?<n>b)", "ab", "<ab>")]
    [DataRow("", "(?<n>a)|(?J:(?<n>b))", "ab", "<a><b>")]
    [DataRow("", "(?J)(?^)(?<n>a)(?<n>b)", "ab", "<ab>")]
    [DataRow("", "(?J)(?<n>a)(?<n>b)(?i)\\k<n>", "abA abB", "<abA>")]
    [DataRow("-r", "(?J)(?<n>a)(?<n>b)", "ab", "<ab|a|b|b>")]
    [DataRow("-r", "(?J)(?<n>a)|(?<n>b)", "ab", "<a|a||><b||b|b>")]
    [DataRow("", "(?J)(?<n>a)(?-J)(?<n>b)", "ab", "!24: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    [DataRow("", "(?J:(?<n>a))|(?<n>b)", "ab", "!21: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    [DataRow("", "(?J)(?|(?<n>a)|(?<m>b))", "ab", "!23: different names for subpatterns of the same number are not allowed")]
    [DataRow("", "(?J)(?:(?<n>a)|(?<n>c))(?<=\\k<n>)", "ac", "!26: length of lookbehind assertion is not limited")]
    public void Build_NameOfSeveralGroups_MatchesAsRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
