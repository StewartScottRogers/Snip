using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class MillerRegexTests
{
    [TestMethod]
    [DataRow("a", "a", true)]
    [DataRow("/b/", "abc", true)]
    [DataRow("/B/i", "abc", true)]
    [DataRow("/B/", "abc", false)]
    [DataRow("\"B\"i", "abc", true)]
    [DataRow("\"", "\"", true)]
    [DataRow("\"x", "\"x", true)]
    [DataRow("\"x\"i", "X", true)]
    public void Compile_MillerForms_StripDelimiters(string text, string input, bool expected)
    {
        Regex regex = MillerRegex.Compile(text);

        Assert.AreEqual(expected, regex.IsMatch(input));
    }

    [TestMethod]
    [DataRow("(?!a)", "error parsing regexp: invalid or unsupported Perl syntax: `(?!`")]
    [DataRow("(?=a)", "error parsing regexp: invalid or unsupported Perl syntax: `(?=`")]
    public void Compile_Lookaround_FailsAsGo(string text, string expected)
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => MillerRegex.Compile(text));

        Assert.AreEqual(expected, exception.Message);
    }

    [TestMethod]
    public void Compile_OtherError_FailsWithParserMessage()
    {
        ArgumentException exception = Assert.ThrowsExactly<ArgumentException>(() => MillerRegex.Compile("a{2,1}"));

        Assert.StartsWith("error parsing regexp: ", exception.Message);
    }

    [TestMethod]
    public void ReplaceFirst_NoMatch_GivesInput()
    {
        string replaced = MillerRegex.ReplaceFirst("abc", MillerRegex.Compile("x"), "y");

        Assert.AreEqual("abc", replaced);
    }

    [TestMethod]
    public void ReplaceFirst_Captures_InterpolatesThemOnce()
    {
        string replaced = MillerRegex.ReplaceFirst("ab_cd ef_gh", MillerRegex.Compile("(..)_(..)"), "\\2:\\1\\0\\9");

        Assert.AreEqual("cd:abab_cd ef_gh", replaced);
    }

    [TestMethod]
    [DataRow("b*", "abc", "-", "-a-c-")]
    [DataRow("x*", "abc", "-", "-a-b-c-")]
    [DataRow("b", "abcb", "[$0]", "a[b]c[b]")]
    public void ReplaceAll_Matches_ReplacesAsGo(string pattern, string input, string template, string expected)
    {
        string replaced = MillerRegex.ReplaceAll(input, MillerRegex.Compile(pattern), template);

        Assert.AreEqual(expected, replaced);
    }
}
