namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>The options <c>a</c> and <c>r</c>. What rg 16.0.0 gives, measured with it.</summary>
[TestClass]
public sealed class Pcre2AsciiClassesTests
{
    [TestMethod]
    [DataRow("", "(?a)\\w+", "a\u00E91_ \u00F8", "<a><1_>")]
    [DataRow("", "(?aW)\\w+\\b", "a\u00E91_ \u00F8", "<a><1_>")]
    [DataRow("", "(?aD)\\d+", "1\u06612", "<1><2>")]
    [DataRow("", "(?aS)\\s", "a\u00A0b c", "< >")]
    [DataRow("", "(?aP)[[:alpha:]]+", "a\u00E9b", "<a><b>")]
    [DataRow("", "(?aT)[[:alpha:]]+", "a\u00E9b", "<a\u00E9b>")]
    [DataRow("", "(?aT)[[:digit:]]+", "1\u06612", "<1><2>")]
    [DataRow("", "(?aP)[[:xdigit:]]+", "1\uFF112", "<1><2>")]
    [DataRow("", "(?aP)\\d+", "1\u06612", "<1\u06612>")]
    [DataRow("", "(?aP)\\w+", "a\u00E9", "<a\u00E9>")]
    [DataRow("", "(?a)\\b.", "\u00E9 a", "<a>")]
    [DataRow("", "(?aW)\\B.", "\u00E9a a", "<\u00E9>")]
    [DataRow("", "(?a)[^\\w]+", "a\u00E9", "<\u00E9>")]
    [DataRow("", "(?a)\\h\\v+", "a\u00A0\u000Bb", "<\u00A0\u000B>")]
    [DataRow("", "(?a)(?-aD)\\d+", "1\u06612", "<1\u06612>")]
    [DataRow("", "(?aD)(?-a)\\d+", "1\u06612", "<1\u06612>")]
    [DataRow("", "(?a)(?^)\\d+", "1\u06612", "<1><2>")]
    [DataRow("", "(?aa)\\d+", "1\u06612", "<1><2>")]
    [DataRow("", "(?a:\\d)\\d", "12 1\u0661 \u06611", "<12><1\u0661>")]
    [DataRow("", "(?aP)(?-aT)[[:digit:]]", "\u0661", "")]
    [DataRow("", "(?aT)(?-aP)[[:digit:]]", "\u0661", "<\u0661>")]
    [DataRow("", "(?a)(?-aP)[[:alpha:]]", "\u00E9", "<\u00E9>")]
    [DataRow("", "(?a)(?-aT)[[:digit:]]", "\u0661", "")]
    [DataRow("", "(?iaP)[[:lower:]]+", "kK\u212A\u017FaA", "<kK><aA>")]
    [DataRow("", "(?iaP)[[:upper:]]+", "aA\u017F", "<aA>")]
    [DataRow("", "(?iaW)\\W+", "kK\u212A\u017F-", "<\u212A\u017F->")]
    [DataRow("", "(?a)", "x", "<><>")]
    [DataRow("", "(?a-)", "x", "<><>")]
    public void Build_ClassHeldToAscii_MatchesAsRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?r)(?i)k+", "kK\u212A", "<kK>")]
    [DataRow("-i", "(?r)k+", "kK\u212A", "<kK>")]
    [DataRow("", "(?ir)\\x{212a}+", "kK\u212A", "<\u212A>")]
    [DataRow("", "(?ir)\\x{17f}+", "sS\u017F", "<\u017F>")]
    [DataRow("", "(?ir)[a-z]+", "sS\u017F\u212A", "<sS>")]
    [DataRow("", "(?ir)[^k]+", "kK\u212A", "<\u212A>")]
    [DataRow("", "(?ir)\u00E9+", "\u00E9\u00C9", "<\u00E9\u00C9>")]
    [DataRow("", "(?ir)\u03C3+", "\u03C3\u03C2\u03A3", "<\u03C3\u03C2\u03A3>")]
    [DataRow("", "(?ir)\\w", "\u212A", "<\u212A>")]
    [DataRow("", "(?ir)(\\x{212a})\\1", "\u212Ak \u212A\u212A", "<\u212A\u212A>")]
    [DataRow("", "(?ir)(k)\\1", "k\u212A kK", "<kK>")]
    [DataRow("", "(?i)(?r)k(?-r)k", "k\u212A \u212Ak", "<k\u212A>")]
    [DataRow("", "(?ir)(?^i)k+", "kK\u212A", "<kK\u212A>")]
    [DataRow("", "(?ir-r)k+", "kK\u212A", "<kK\u212A>")]
    public void Build_CaseHeldApart_MatchesAsRg(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    [DataRow("", "(?aQ)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?aX)", "a", "!6: unrecognized character after (? or (?-")]
    [DataRow("", "(?-aX)", "a", "!7: unrecognized character after (? or (?-")]
    [DataRow("", "(?a-a-)", "a", "!8: invalid hyphen in option setting")]
    [DataRow("", "(?aD", "a", "!8: missing closing parenthesis")]
    public void Build_Fault_IsAtRgsOffset(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));
}
