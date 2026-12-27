namespace Snip.Ripgrep.Matcher;

/// <summary>Pins the letters that are one when case is ignored, as measured with rg 16.0.0 for every code point.</summary>
[TestClass]
public sealed class CaseFoldingTests
{
    [TestMethod]
    [DataRow('a', "Aa")]
    [DataRow('S', "Ss\u017F")]
    [DataRow('\u017F', "Ss\u017F")]
    [DataRow('\u212A', "Kk\u212A")]
    [DataRow('\u00E5', "\u00C5\u00E5\u212B")]
    [DataRow('\u01C5', "\u01C4\u01C5\u01C6")]
    [DataRow('\u1FBE', "\u0345\u0399\u03B9\u1FBE")]
    [DataRow('\u03C2', "\u03A3\u03C2\u03C3")]
    [DataRow('\u03F4', "\u0398\u03B8\u03D1\u03F4")]
    [DataRow('\u1C85', "\u0422\u0442\u1C84\u1C85")]
    [DataRow('\u1C88', "\u1C88\uA64A\uA64B")]
    [DataRow('\u1FD3', "\u0390\u1FD3")]
    [DataRow('\u1FE3', "\u03B0\u1FE3")]
    [DataRow('\uFB05', "\uFB05\uFB06")]
    [DataRow('\u1E9E', "\u00DF\u1E9E")]
    [DataRow('\uA7DC', "\u019B\uA7DC")]
    [DataRow('\u0130', "\u0130")]
    [DataRow('\u0131', "\u0131")]
    [DataRow('1', "1")]
    public void FormsOf_Character_AreThoseRgFinds(char character, string expected) =>
        Assert.AreEqual(expected, string.Concat(CaseFolding.FormsOf(character).Select(form => (char)form)));

    [TestMethod]
    public void Letters_All_AreAsManyAsRgFolds()
    {
        int[] basic = [.. CaseFolding.Letters.Where(letter => letter <= char.MaxValue)];

        Assert.HasCount(2938, CaseFolding.Letters);
        Assert.HasCount(2374, basic);
        Assert.HasCount(1454, CaseFolding.Letters.Select(letter => CaseFolding.FormsOf(letter)[0]).Distinct());
        Assert.IsTrue(CaseFolding.Letters.All(letter => CaseFolding.FormsOf(letter).Contains(letter)));
    }

    [TestMethod]
    public void Fold_EveryLetter_IsWrittenInItsFirstFormWithoutMovingWhatFollows()
    {
        foreach (int letter in CaseFolding.Letters)
        {
            string text = char.ConvertFromUtf32(letter);

            string folded = CaseFolding.Fold(text + "1");

            Assert.AreEqual(char.ConvertFromUtf32(CaseFolding.FormsOf(letter)[0]) + "1", folded);
            Assert.AreEqual(text.Length + 1, folded.Length);
        }
    }

    [TestMethod]
    [DataRow("A", 0, true)]
    [DataRow("a", 0, false)]
    [DataRow("\u01C5", 0, false)]
    [DataRow("\u2160", 0, true)]
    [DataRow("\u2170", 0, false)]
    [DataRow("\u24B6", 0, true)]
    [DataRow("\u24D0", 0, false)]
    [DataRow("\uD801\uDC00", 0, true)]
    [DataRow("\uD801\uDC00", 1, false)]
    [DataRow("\uD83C\uDD30", 0, true)]
    [DataRow("\uD83C\uDD8A", 0, false)]
    [DataRow("\uD801", 0, false)]
    public void IsUppercaseAt_Character_FollowsRg(string text, int index, bool expected) =>
        Assert.AreEqual(expected, CaseFolding.IsUppercaseAt(text, index));
}
