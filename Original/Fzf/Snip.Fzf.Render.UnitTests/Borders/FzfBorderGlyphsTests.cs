using Snip.Fzf.Options.Typed.Border;

namespace Snip.Fzf.Render.Borders;

[TestClass]
public sealed class FzfBorderGlyphsTests
{
    [TestMethod]
    [DataRow(FzfBorderStyle.Rounded, "├", "┤")]
    [DataRow(FzfBorderStyle.Sharp, "├", "┤")]
    [DataRow(FzfBorderStyle.Bold, "┣", "┫")]
    [DataRow(FzfBorderStyle.Block, "▌", "▐")]
    [DataRow(FzfBorderStyle.ThinBlock, "▏", "▕")]
    [DataRow(FzfBorderStyle.Double, "╠", "╣")]
    [DataRow(FzfBorderStyle.Dashed, "├", "┤")]
    [DataRow(FzfBorderStyle.Line, "├", "┤")]
    public void For_Unicode_GivesFzfsSeparatorJoins(FzfBorderStyle style, string leftMid, string rightMid)
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(style, true);

        Assert.AreEqual(leftMid, glyphs.LeftMid);
        Assert.AreEqual(rightMid, glyphs.RightMid);
    }

    [TestMethod]
    public void For_NoUnicode_GivesFzfsAsciiSet()
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(FzfBorderStyle.Bold, false);

        Assert.AreEqual(new FzfBorderGlyphs("-", "-", "|", "|", "+", "+", "+", "+", "+", "+"), glyphs);
    }

    [TestMethod]
    [DataRow(FzfBorderStyle.None, true)]
    [DataRow(FzfBorderStyle.None, false)]
    [DataRow(FzfBorderStyle.Undefined, true)]
    public void For_NoBorder_GivesSpaces(FzfBorderStyle style, bool unicode)
    {
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(style, unicode);

        Assert.AreEqual(new FzfBorderGlyphs(" ", " ", " ", " ", " ", " ", " ", " ", " ", " "), glyphs);
    }
}
