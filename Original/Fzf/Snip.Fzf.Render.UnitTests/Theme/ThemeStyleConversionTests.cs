using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using A = Snip.Fzf.Terminal.Model.CellAttributes;
using T = Snip.Fzf.Options.Typed.Theme.FzfTextAttributes;

namespace Snip.Fzf.Render.Theme;

/// <summary><see cref="ThemeStyleConversion"/> follows fzf 0.76.0's <c>initPalette</c> and its light renderer's <c>attrCodes</c> and <c>colorCodes</c>.</summary>
[TestClass]
public sealed class ThemeStyleConversionTests
{
    [TestMethod]
    public void ToCellAttributes_EveryDrawnAttribute_MapsToItsCellAttribute()
    {
        int bits = (int)(T.Dim | T.Italic | T.Underline | T.Blink | T.Reverse | T.StrikeThrough) | ThemeColour.BoldForce;

        A attributes = ThemeStyleConversion.ToCellAttributes(bits);

        Assert.AreEqual(A.Bold | A.Dim | A.Italic | A.Underline | A.Blink | A.Reverse | A.Strikethrough, attributes);
    }

    [TestMethod]
    public void ToCellAttributes_RegularAndStrip_DrawNothing()
    {
        A attributes = ThemeStyleConversion.ToCellAttributes((int)(T.Regular | T.Strip));

        Assert.AreEqual(A.None, attributes);
    }

    [TestMethod]
    public void ToTerminalColour_Rgb_KeepsItsParts()
    {
        TerminalColour colour = ThemeStyleConversion.ToTerminalColour(FzfColor.Rgb(0x102030));

        Assert.AreEqual(TerminalColour.FromRgb(0x10, 0x20, 0x30), colour);
    }

    [TestMethod]
    public void ToTerminalColour_UndefinedAndDefault_AreTheTerminalDefault()
    {
        Assert.AreEqual(TerminalColour.Default, ThemeStyleConversion.ToTerminalColour(FzfColor.Undefined));
        Assert.AreEqual(TerminalColour.Default, ThemeStyleConversion.ToTerminalColour(FzfColor.Default));
    }

    [TestMethod]
    public void Pair_ReversedUndefinedForeground_KeepsTheBackground()
    {
        ThemeColour foreground = new(FzfColor.Undefined, ThemeColour.Reverse);

        CellStyle style = ThemeStyleConversion.Pair(foreground, new ThemeColour(FzfColor.Ansi(4), 0));

        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.FromAnsi(4), A.Reverse), style);
    }

    [TestMethod]
    public void Pair_DefaultForegroundNotReversed_KeepsTheBackground()
    {
        CellStyle style = ThemeStyleConversion.Pair(new ThemeColour(FzfColor.Default, 0), new ThemeColour(FzfColor.Ansi(4), 0));

        Assert.AreEqual(new CellStyle(TerminalColour.Default, TerminalColour.FromAnsi(4), A.None), style);
    }

    [TestMethod]
    public void ToColorAttribute_BoldForce_IsBold()
    {
        FzfColorAttribute attribute = ThemeStyleConversion.ToColorAttribute(new ThemeColour(FzfColor.Ansi(2), ThemeColour.BoldForce | (int)T.Italic));

        Assert.AreEqual(new FzfColorAttribute(FzfColor.Ansi(2), T.Bold | T.Italic), attribute);
    }
}
