namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>What rg 16.0.0 gives, measured with it.</summary>
[TestClass]
public sealed class BackReferenceTextTests
{
    [TestMethod]
    [DataRow("-i", "(\\w)\\1", "s\u017F \u03C3\u03C2 \u1FE3\u03B0 \uFB05\uFB06 K\u212A ab", "<s\u017F><\u03C3\u03C2><\u1FE3\u03B0><\uFB05\uFB06><K\u212A>")]
    [DataRow("-i", "(\\w+) \\1", "\u03C3\u03BF\u03C2 \u03A3\u039F\u03A3", "<\u03C3\u03BF\u03C2 \u03A3\u039F\u03A3>")]
    [DataRow("-i", "(.)\\1", "\uD801\uDC00\uD801\uDC28", "<\uD801\uDC00\uD801\uDC28>")]
    [DataRow("-i", "(?(?=(.)\\1)..|x)", "\u03C3\u03C2 x", "<\u03C3\u03C2><x>")]
    [DataRow("", "(\\w)(?i:\\1)", "\u03C3\u03C2 aA", "<\u03C3\u03C2><aA>")]
    [DataRow("", "(\\w)\\1", "\u03C3\u03C2 aA \u03C2\u03C2", "<\u03C2\u03C2>")]
    [DataRow("", "(\\w)(?i:\\1)\\1", "aAa \u03C3\u03C3\u03C3 \u03C3\u03A3\u03C2", "<aAa><\u03C3\u03C3\u03C3>")]
    [DataRow("", "(\\w)(?i:\\1)\u03C2", "aA\u03C2 aA\u03C3 \u0416\u0436\u03C2", "<aA\u03C2><\u0416\u0436\u03C2>")]
    public void FindCaptures_BackReference_MatchesWhatRgMatches(string options, string pattern, string text, string expected) =>
        Assert.AreEqual(expected, Pcre2Run.Of(options, pattern, text));

    [TestMethod]
    public void Unify_AsciiText_IsTheTextItself()
    {
        BackReferenceText references = Read("(a)\\1")!;
        string text = "aA";

        Assert.AreSame(text, references.Unify(text));
        Assert.AreSame(text, references.Unify(text));
    }

    [TestMethod]
    public void Unify_SameTextForAnotherPattern_IsWorkedOutAgain()
    {
        string text = "\u03C3\u03C2";

        Assert.AreEqual("\u03A3\u03A3", Read("(a)\\1")!.Unify(text));
        Assert.AreEqual(text, Read("(a)\\1(?-i:\u03C2)")!.Unify(text));
    }

    [TestMethod]
    [DataRow("a")]
    [DataRow("(a)(?-i:\\1)")]
    [DataRow("(a)\\1(?-i:\\1)")]
    public void For_NoBackReferenceThatAlwaysIgnoresCase_IsNull(string pattern) => Assert.IsNull(Read(pattern));

    private static BackReferenceText? Read(string pattern) =>
        BackReferenceText.For(Pcre2Pattern.Read(pattern, default(Pcre2Flags) with { IgnoresCase = true, IsUnicode = true }));
}
