namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2GroupTableTests
{
    [TestMethod]
    [DataRow("-r", "(?<n>a)b", "ab ab", "<ab|a||a><ab|a||a>")]
    [DataRow("-r", "(?P<n>a)b", "ab ab", "<ab|a||a><ab|a||a>")]
    [DataRow("-r", "(?'n'a)b", "ab ab", "<ab|a||a><ab|a||a>")]
    [DataRow("-r", "(?<n>a)\\k<n>|(b)", "ab ab", "<b||b|><b||b|>")]
    [DataRow("-r", "(?<_n9>a)(b)", "ab ab", "<ab|a|b|><ab|a|b|>")]
    [DataRow("-r", "(?<\u00E9>a)b", "ab ab", "<ab|a||><ab|a||>")]
    [DataRow("-r", "(?|(?<n>a)|(?<n>b))", "ab ab", "<a|a||a><b|b||b><a|a||a><b|b||b>")]
    [DataRow("-r", "(?<n>a)(?<m>b)", "ab ab", "<ab|a|b|a><ab|a|b|a>")]
    public void OpenNamed_Name_IsReadAsInRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?<n>a)(?<n>b)", "ab", "!15: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    [DataRow("", "(?<1>a)", "ab", "!6: subpattern name must start with a non-digit")]
    [DataRow("", "(?<>a)", "ab", "!6: subpattern name expected")]
    [DataRow("", "(?<", "ab", "!6: subpattern name expected")]
    [DataRow("", "(?<n", "ab", "!7: syntax error in subpattern name (missing terminator?)")]
    [DataRow("", "(?<n-m>a)", "ab", "!7: syntax error in subpattern name (missing terminator?)")]
    [DataRow("", "(?'n>a)", "ab", "!7: syntax error in subpattern name (missing terminator?)")]
    [DataRow("", "(?P<", "ab", "!7: subpattern name expected")]
    [DataRow("", "(?P<n", "ab", "!8: syntax error in subpattern name (missing terminator?)")]
    [DataRow("", "(?|(?<n>a)|(?<m>b))", "ab", "!19: different names for subpatterns of the same number are not allowed")]
    [DataRow("", "(?<nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn>a)", "ab", "!135: subpattern name is too long (maximum 128 code units)")]
    [DataRow("", "(?<n>\u00E9)(?<n>b)", "ab", "!16: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    [DataRow("", "(?<\u00E9\uD83D\uDE00>a)", "ab", "!8: syntax error in subpattern name (missing terminator?)")]
    [DataRow("", "(?P<n>a)(?|(b)|(?<n>c))", "ab", "!23: two named subpatterns have the same name (PCRE2_DUPNAMES not set)")]
    public void OpenNamed_Fault_IsAtRgsOffset(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?<nnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnnn>a)", "ab", "<a>")]
    public void OpenNamed_LongestName_IsTaken(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("--no-unicode", "(?<\u00E9>a)", "ab", "!6: subpattern name expected")]
    [DataRow("--no-unicode", "(?<n>a)", "ab", "<a>")]
    public void OpenNamed_WithoutUnicode_TakesOnlyAscii(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
