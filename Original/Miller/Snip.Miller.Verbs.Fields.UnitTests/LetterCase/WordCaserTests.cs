namespace Snip.Miller.Verbs.Fields.LetterCase;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class WordCaserTests
{
    [TestMethod]
    [DataRow("", "")]
    [DataRow("abc Xyz 1", "ABC XYZ 1")]
    [DataRow("straße", "STRASSE")]
    [DataRow("éàñ", "ÉÀÑ")]
    [DataRow("ıiİ", "IIİ")]
    [DataRow("ﬁn ŉ ǰ", "FIN ʼN J̌")]
    [DataRow("ǆ ǅ Ǆ", "Ǆ Ǆ Ǆ")]
    [DataRow("ᾳ ᾼ", "ΑΙ ΑΙ")]
    [DataRow("ა Ა", "Ა Ა")]
    [DataRow("𐐨", "𐐀")]
    [DataRow("漢字", "漢字")]
    public void ToUpper_Text_GivesFullUpperCase(string text, string expected) => Assert.AreEqual(expected, WordCaser.ToUpper(text));

    [TestMethod]
    [DataRow("", "")]
    [DataRow("ABC xYZ 1", "abc xyz 1")]
    [DataRow("ẞ ÉÀÑ", "ß éàñ")]
    [DataRow("İI", "i̇i")]
    [DataRow("ΟΔΟΣ", "οδος")]
    [DataRow("ΟΔΟΣ ΟΔΟΣ", "οδος οδος")]
    [DataRow("ΣΑΣΑ", "σασα")]
    [DataRow("Σ", "σ")]
    [DataRow("ΑΣ.Α", "ασ.α")]
    [DataRow("ΑΣ1Α", "ας1α")]
    [DataRow("Α.Σ", "α.ς")]
    [DataRow("1Σ", "1σ")]
    public void ToLower_Text_EndsAWordWithFinalSigma(string text, string expected) => Assert.AreEqual(expected, WordCaser.ToLower(text));

    [TestMethod]
    [DataRow("", "")]
    [DataRow("hELLO wORLD", "Hello world")]
    [DataRow("éCOLE", "École")]
    [DataRow("ßA", "ßa")]
    [DataRow("ǆA", "Ǆa")]
    [DataRow("ıİ", "Ii")]
    [DataRow("ΟΔΟΣ", "Οδοσ")]
    [DataRow("𐐨𐐀", "𐐀𐐨")]
    public void ToSentence_Text_CapitalizesTheFirstCharacterOnly(string text, string expected) => Assert.AreEqual(expected, WordCaser.ToSentence(text));

    [TestMethod]
    [DataRow("", "")]
    [DataRow("hELLO wORLD", "Hello World")]
    [DataRow("don't o.k. a..b a_b a-b", "Don't O.k. A..B A_b A-B")]
    [DataRow("1st 2ND", "1St 2Nd")]
    [DataRow("ßa ǆa ﬁn ა", "Ssa ǅa Fin ა")]
    [DataRow("ΟΔΟΣ ΣΑΣ", "Οδος Σας")]
    [DataRow("ΑΣ..Α", "Ασ..Α")]
    [DataRow("ΑΣ.Α", "Ασ.α")]
    [DataRow("éa éa", "Éa Éa")]
    [DataRow("漢a", "漢A")]
    public void ToTitle_Text_CapitalizesEachWord(string text, string expected) => Assert.AreEqual(expected, WordCaser.ToTitle(text));

    [TestMethod]
    public void ToLower_SigmaBeforeManyAccents_LooksThirtyOneCharactersAhead()
    {
        string near = "ΑΣ" + new string('\u0301', 30) + "Α";
        string far = "ΑΣ" + new string('\u0301', 31) + "Α";

        Assert.StartsWith("ασ", WordCaser.ToLower(near));
        Assert.StartsWith("ας", WordCaser.ToLower(far));
    }

    [TestMethod]
    public void ToTitle_BreakBetweenASigmaAndALetter_StartsAWord() => Assert.AreEqual("Ασ\u200BΑ", WordCaser.ToTitle("ΑΣ\u200BΑ"));

    /// <summary>Sentence case alone gives U+FFFD, as in mlr. A real U+FFFD stays one.</summary>
    [TestMethod]
    public void AnyCase_BytesThatAreNotUtf8_AreKeptButInSentenceCase()
    {
        const string text = "\udcffa\uFFFDB\udc80\U0001F480c";

        Assert.AreEqual("\udcffA\uFFFDB\udc80\U0001F480C", WordCaser.ToUpper(text));
        Assert.AreEqual("\udcffa\uFFFDb\udc80\U0001F480c", WordCaser.ToLower(text));
        Assert.AreEqual("X\udcffY Z", WordCaser.ToTitle("x\udcffy z"));
        Assert.AreEqual("X\uFFFDy z", WordCaser.ToSentence("x\udcffY z"));
    }
}
