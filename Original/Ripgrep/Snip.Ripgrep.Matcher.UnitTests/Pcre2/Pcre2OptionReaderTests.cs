namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it, except where the text says what snip search does not support.</summary>
[TestClass]
public sealed class Pcre2OptionReaderTests
{
    [TestMethod]
    [DataRow("-r", "(?i)a", "aA b\taa", "<a|||><A|||><a|||><a|||>")]
    [DataRow("-r", "a(?i)a", "aA b\taa", "<aA|||><aa|||>")]
    [DataRow("-r", "(?i:a)a", "aA b\taa", "<aa|||>")]
    [DataRow("-r", "(?:(?i)a)a", "aA b\taa", "<aa|||>")]
    [DataRow("-r", "(?i)a(?-i)a", "aA b\taa", "<aa|||>")]
    [DataRow("-r", "(?-i)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?x)a b # c", "aA b\taa", "!15: missing closing parenthesis")]
    [DataRow("-r", "(?x:a a)", "aA b\taa", "<aa|||>")]
    [DataRow("-r", "(?x)(?-x)a ", "aA b\taa", "")]
    [DataRow("-r", "(?s).", "aA b\taa", "<a|||><A|||>< |||><b|||><\t|||><a|||><a|||>")]
    [DataRow("-r", "(?m)^a", "aA b\taa", "<a|||>")]
    [DataRow("-r", "(?-m)a$", "aA b\taa", "<a|||>")]
    [DataRow("-r", "(?U)a+", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?U)a+?", "aA b\taa", "<a|||><aa|||>")]
    [DataRow("-r", "(?U)a++", "aA b\taa", "<a|||><aa|||>")]
    [DataRow("-r", "(?-U)a+", "aA b\taa", "<a|||><aa|||>")]
    [DataRow("-r", "(?n)(a)(?<n>a)", "aA b\taa", "<aa|a||a>")]
    [DataRow("-r", "(?^)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?i)(?^)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?i)(?^i)a", "aA b\taa", "<a|||><A|||><a|||><a|||>")]
    [DataRow("-r", "(?^:a)", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?ix-sm)A a", "aA b\taa", "<aA|||><aa|||>")]
    [DataRow("-r", "(?xx)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?-xx)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?-)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?i-i)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?:a|(?i)a|a)", "aA b\taa", "<a|||><A|||><a|||><a|||>")]
    [DataRow("-r", "(?-J)a", "aA b\taa", "<a|||><a|||><a|||>")]
    [DataRow("-r", "(?n:(a))(a)", "aA b\taa", "<aa|a||>")]
    [DataRow("-r", "(?im-sx:a)", "aA b\taa", "<a|||><A|||><a|||><a|||>")]
    public void Read_Setting_ChangesWhatFollows(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?i", "a", "!7: missing closing parenthesis")]
    [DataRow("", "(?iz)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?^-i)a", "a", "!6: invalid hyphen in option setting")]
    [DataRow("", "(?--i)", "a", "!6: invalid hyphen in option setting")]
    [DataRow("", "(?-^)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?i:", "a", "!8: missing closing parenthesis")]
    [DataRow("", "(?i^)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?q)", "a", "!5: unrecognized character after (? or (?-")]
    [DataRow("", "(?-1x)", "a", "!7: reference to non-existent subpattern")]
    [DataRow("", "(?i\u00E9)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?x-", "a", "!8: missing closing parenthesis")]
    public void Read_Fault_IsAtRgsOffset(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?J)a", "ab", "!5: snip search does not support the option J")]
    [DataRow("", "(?a)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?r)a", "ab", "!5: snip search does not support the option r")]
    [DataRow("", "(?aD)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?aT)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?aP)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?aS)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?aW)a", "ab", "!5: snip search does not support the option a")]
    [DataRow("", "(?-a)a", "ab", "<a>")]
    [DataRow("", "(?-r)a", "ab", "<a>")]
    [DataRow("", "(?^a)a", "ab", "!6: snip search does not support the option a")]
    [DataRow("", "(?aX)a", "ab", "!6: unrecognized character after (? or (?-")]
    public void Read_SettingDotNetHasNot_IsRefused(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
