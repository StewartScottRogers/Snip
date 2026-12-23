using System.Text.RegularExpressions;
using Snip.GoRegex;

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
    [DataRow("(?i)(", "error parsing regexp: missing closing ): `(?i)(`")]
    [DataRow("a{2,1}", "error parsing regexp: invalid repeat count: `{2,1}`")]
    public void Compile_PatternGoRefuses_FailsAsGo(string text, string expected)
    {
        GoRegexSyntaxException exception = Assert.ThrowsExactly<GoRegexSyntaxException>(() => MillerRegex.Compile(text));

        Assert.AreEqual(expected, exception.Message);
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

    // Each measured with mlr 6.24.0: mlr rename -g "(?P<x>b)(?P<01>c),TEMPLATE".
    [TestMethod]
    [DataRow("$1", "ab")]
    [DataRow("$01", "ac")]
    [DataRow("$0", "abc")]
    [DataRow("$00", "a")]
    [DataRow("$2", "ac")]
    [DataRow("$3", "a")]
    [DataRow("${x}", "ab")]
    [DataRow("$xy", "a")]
    [DataRow("${1", "a${1")]
    [DataRow("$$1", "a$1")]
    [DataRow("$1x", "a")]
    [DataRow("$x\u00E9", "a")]
    [DataRow("$\u0663", "a")]
    [DataRow("$99999999999", "a")]
    [DataRow("${}", "a${}")]
    public void ReplaceAll_Template_ExpandsAsGo(string template, string expected)
    {
        Assert.AreEqual(expected, MillerRegex.ReplaceAll("abc", MillerRegex.Compile("(?P<x>b)(?P<01>c)"), template));
    }
}
