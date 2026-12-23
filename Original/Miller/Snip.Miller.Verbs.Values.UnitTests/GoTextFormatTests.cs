namespace Snip.Miller.Verbs.Values;

/// <summary>Every expectation is measured with <c>format-values -s</c> of the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class GoTextFormatTests
{
    [TestMethod]
    [DataRow("a%sb", "ab", "aabb")]
    [DataRow("%08s", "abé\"c", "000abé\"c")]
    [DataRow("%-08s|", "ab", "ab      |")]
    [DataRow("%.2s", "a\U0001f600c", "a\U0001f600")]
    [DataRow("%.s", "ab", "")]
    [DataRow("%5.1q", "ab", "  \"a\"")]
    [DataRow("%q", "abé\"c", "\"abé\\\"c\"")]
    [DataRow("%+q", "abé\"c", "\"ab\\u00e9\\\"c\"")]
    [DataRow("%#q", "abé\"c", "`abé\"c`")]
    [DataRow("%#q", "ab`c\\d", "\"ab`c\\\\d\"")]
    [DataRow("%v", "ab", "ab")]
    [DataRow("%#v", "ab", "\"ab\"")]
    [DataRow("%#w", "ab", "%!w(string=\"ab\")")]
    [DataRow("%T", "ab", "string")]
    [DataRow("%.2T", "ab", "st")]
    [DataRow("%t", "ab", "%!t(string=ab)")]
    [DataRow("é%é|", "ab", "é%!é(string=ab)|")]
    [DataRow("%", "ab", "%!(NOVERB)%!(EXTRA string=ab)")]
    [DataRow("%5", "ab", "%!(NOVERB)%!(EXTRA string=ab)")]
    [DataRow("%5.", "ab", "%!.(string=   ab)")]
    [DataRow("%99999999999s", "ab", "%!(NOVERB)%!(EXTRA string=ab)")]
    [DataRow("%.99999999999s", "ab", "%!(NOVERB)%!(EXTRA string=ab)")]
    [DataRow("%*d", "ab", "%!(BADWIDTH)%!d(MISSING)")]
    [DataRow("%08.*s|", "ab", "%!(BADPREC)%!s(MISSING)|")]
    [DataRow("%8*s|", "ab", "%!*(string=      ab)s|")]
    [DataRow("%*", "ab", "%!(BADWIDTH)%!(NOVERB)")]
    public void Format_Directive_GivesGosText(string format, string value, string expected) =>
        Assert.AreEqual(expected, GoTextFormat.Parse(format).Format(value));
}
