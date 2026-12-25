namespace Snip.Fzf.Algorithm;

[TestClass]
public sealed class LatinNormalizationTests
{
    [TestMethod]
    [DataRow(0x00E1, 'a')]
    [DataRow(0xFF07, '\'')]
    [DataRow(0xFF3C, '\\')]
    [DataRow(0x1EBF, 'e')]
    [DataRow(0x1EA4, 'A')]
    [DataRow(0x1EF1, 'u')]
    [DataRow('a', 'a')]
    [DataRow(0x4E2D, 0x4E2D)]
    public void NormalizeRune_Rune_FoldsAsFzf(int rune, int expected)
    {
        Assert.AreEqual(expected, LatinNormalization.NormalizeRune(rune));
    }

    [TestMethod]
    public void Normalize_Text_FoldsEveryLatinLetter()
    {
        Assert.AreEqual("Cafe ZURICH \U0001F600", LatinNormalization.Normalize("Café ZÜRICH \U0001F600"));
    }
}
