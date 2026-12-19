using System.Text;

namespace Snip.Fzf.Render.List;

[TestClass]
public sealed class FzfLeftTrimTests
{
    [TestMethod]
    public void Trim_TextThatFits_KeepsItAll()
    {
        (Rune[] runes, int trimmed) = FzfLeftTrim.Trim(Runes("abc"), 5, 2, 8);

        Assert.AreEqual("abc", string.Concat(runes));
        Assert.AreEqual(0, trimmed);
    }

    [TestMethod]
    public void Trim_LongText_KeepsTheRightEndThatFits()
    {
        (Rune[] runes, int trimmed) = FzfLeftTrim.Trim(Runes("abcdefghijklmnopqrstuvwxyz"), 12, 2, 8);

        Assert.AreEqual("qrstuvwxyz", string.Concat(runes));
        Assert.AreEqual(16, trimmed);
    }

    [TestMethod]
    public void Trim_NoRoomBesideTheEllipsis_DropsEverything()
    {
        (Rune[] runes, int trimmed) = FzfLeftTrim.Trim(Runes("ab"), -1, 2, 8);

        Assert.IsEmpty(runes);
        Assert.AreEqual(2, trimmed);
    }

    private static Rune[] Runes(string text) => [.. text.EnumerateRunes()];
}
