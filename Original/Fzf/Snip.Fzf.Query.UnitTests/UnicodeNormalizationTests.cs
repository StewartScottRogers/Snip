using System.Text;

namespace Snip.Fzf.Query;

[TestClass]
public sealed class UnicodeNormalizationTests
{
    // Expected values from Unicode 15.0.0's NormalizationTest.txt.
    [TestMethod]
    [DataRow("\u00e9", "e\u0301", "\u00e9", DisplayName = "A letter and a mark")]
    [DataRow("\u1e69", "s\u0323\u0307", "\u1e69", DisplayName = "A letter that decomposes twice")]
    [DataRow("s\u0307\u0323", "s\u0323\u0307", "\u1e69", DisplayName = "Marks out of order")]
    [DataRow("e\u0301\u0301", "e\u0301\u0301", "\u00e9\u0301", DisplayName = "A second mark of the same class is blocked")]
    [DataRow("a\u0300\u05ae\u0315\u0062", "a\u05ae\u0300\u0315b", "\u00e0\u05ae\u0315b", DisplayName = "A mark composes past one of a lower class")]
    [DataRow("\u0301e", "\u0301e", "\u0301e", DisplayName = "A mark that starts the text")]
    [DataRow("\u0301\u0323", "\u0323\u0301", "\u0323\u0301", DisplayName = "Marks out of order that start the text")]
    [DataRow("\u212b", "A\u030a", "\u00c5", DisplayName = "A singleton comes back as another letter")]
    [DataRow("\u0958", "\u0915\u093c", "\u0915\u093c", DisplayName = "A composition exclusion stays apart")]
    [DataRow("\u0344", "\u0308\u0301", "\u0308\u0301", DisplayName = "A mark of two marks stays apart")]
    [DataRow("\uac00", "\u1100\u1161", "\uac00", DisplayName = "A Hangul syllable of two letters")]
    [DataRow("\uac01", "\u1100\u1161\u11a8", "\uac01", DisplayName = "A Hangul syllable of three letters")]
    [DataRow("\uac01\u11a8", "\u1100\u1161\u11a8\u11a8", "\uac01\u11a8", DisplayName = "A whole syllable takes no more letters")]
    [DataRow("\u1100\u1100\u1161\u1161\u11a7", "\u1100\u1100\u1161\u1161\u11a7", "\u1100\uac00\u1161\u11a7", DisplayName = "Hangul letters that do not join")]
    [DataRow("\u0b47\u0b3e", "\u0b47\u0b3e", "\u0b4b", DisplayName = "A second part that is no mark")]
    [DataRow("\U0001d15e", "\U0001d157\U0001d165", "\U0001d157\U0001d165", DisplayName = "Characters past U+FFFF")]
    [DataRow("\U0001109a", "\U00011099\U000110ba", "\U0001109a", DisplayName = "A pair past U+FFFF")]
    public void DecomposeAndCompose_Text_GiveItsNormalForms(string text, string decomposed, string composed)
    {
        List<int>? actual = UnicodeNormalization.Decompose(Runes(text));

        Assert.IsNotNull(actual);
        CollectionAssert.AreEqual(Runes(decomposed), actual);
        CollectionAssert.AreEqual(Runes(composed), UnicodeNormalization.Compose(actual));
    }

    [TestMethod]
    public void DecomposeAndCompose_EveryLatinGreekCyrillicAndKanaCharacter_AgreesWithDotNet()
    {
        for (int rune = 0x20; rune < 0x3100; rune++)
        {
            string text = char.ConvertFromUtf32(rune);
            bool isOldLetter = rune is < 0x530 or (>= 0x1E00 and < 0x2000) or >= 0x3040;
            if (isOldLetter)
            {
                List<int> decomposed = UnicodeNormalization.Decompose([rune])!;
                CollectionAssert.AreEqual(Runes(text.Normalize(NormalizationForm.FormD)), decomposed, $"U+{rune:X4}");
                CollectionAssert.AreEqual(Runes(text.Normalize(NormalizationForm.FormC)), UnicodeNormalization.Compose(decomposed), $"U+{rune:X4}");
            }
        }
    }

    [TestMethod]
    [DataRow("\u0301", 30, true)]
    [DataRow("\u0301", 31, false)]
    [DataRow("\u1161", 31, false)]
    [DataRow("\u0b3e", 31, false)]
    [DataRow("a", 31, true)]
    public void Decompose_MarksInARow_GivesNothingPastThirty(string mark, int count, bool decomposes) =>
        Assert.AreEqual(decomposes, UnicodeNormalization.Decompose(Runes("e" + string.Concat(Enumerable.Repeat(mark, count)))) is not null);

    [TestMethod]
    [DataRow(0x41, 0)]
    [DataRow(0x2FF, 0)]
    [DataRow(0x300, 230)]
    [DataRow(0x314, 230)]
    [DataRow(0x315, 232)]
    [DataRow(0x327, 202)]
    [DataRow(0x34F, 0)]
    [DataRow(0x1E94A, 7)]
    [DataRow(0x10FFFF, 0)]
    public void CombiningClass_Character_IsItsClassInUnicode15(int rune, int expected) =>
        Assert.AreEqual(expected, UnicodeNormalization.CombiningClass(rune));

    private static List<int> Runes(string text) => [.. text.EnumerateRunes().Select(rune => rune.Value)];
}
