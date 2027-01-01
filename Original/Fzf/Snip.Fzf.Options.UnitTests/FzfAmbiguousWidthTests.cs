namespace Snip.Fzf.Options;

/// <summary>The columns characters of ambiguous East Asian width take, as fzf's <c>--ambidouble</c> sets them.</summary>
[TestClass]
public sealed class FzfAmbiguousWidthTests
{
    [TestMethod]
    [DataRow("▌", 1, 2)]
    [DataRow("─", 1, 2)]
    [DataRow("·", 1, 2)]
    [DataRow("a", 1, 1)]
    [DataRow("漢", 2, 2)]
    [DataRow("\u0301", 0, 0)]
    public void Of_CountsAnAmbiguousCharacterTwiceOnlyInsideTheScope(string text, int narrow, int wide)
    {
        Assert.AreEqual(narrow, FzfDisplayWidth.Of(text));
        using (FzfDisplayWidth.CountAmbiguousAsWide(wide: true, unicode: true))
        {
            Assert.AreEqual(wide, FzfDisplayWidth.Of(text));
        }

        Assert.AreEqual(narrow, FzfDisplayWidth.Of(text));
    }

    [TestMethod]
    [DataRow(false, true, 1)]
    [DataRow(true, true, 2)]
    [DataRow(true, false, 1)]
    public void BorderGlyphColumns_AreTwoOnlyForWideBoxDrawing(bool wide, bool unicode, int columns)
    {
        using IDisposable scope = FzfDisplayWidth.CountAmbiguousAsWide(wide, unicode);

        Assert.AreEqual(columns, FzfDisplayWidth.BorderGlyphColumns);
    }
}
