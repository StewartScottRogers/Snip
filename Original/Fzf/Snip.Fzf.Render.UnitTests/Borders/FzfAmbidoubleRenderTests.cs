using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Preview;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>What <c>--ambidouble</c> changes on screen, from fzf 0.76.0's <c>src/terminal.go</c>.</summary>
[TestClass]
public sealed class FzfAmbidoubleRenderTests
{
    [TestMethod]
    public void ABorderSide_TakesItsTwoColumnGlyphAndASpace()
    {
        Assert.AreEqual(4, FzfLayoutRules.Columns(FzfBorderStyle.Rounded));
        using IDisposable wide = FzfDisplayWidth.CountAmbiguousAsWide(wide: true, unicode: true);

        Assert.AreEqual(6, FzfLayoutRules.Columns(FzfBorderStyle.Rounded));
        Assert.AreEqual(new FzfRectangle(1, 3, 6, 1), FzfBorderStyle.Rounded.Inner(new FzfRectangle(0, 0, 12, 3)));
    }

    [TestMethod]
    public void TheScrollbar_BecomesTheAsciiOne()
    {
        FzfOptions options = FzfOptions.Default;
        Assert.AreEqual("│", FzfAdvancedListSettings.From(options, _ => null).Scrollbar);
        Assert.AreEqual("│", FzfPreviewSettings.From(options, _ => null).Scrollbar);
        using IDisposable wide = FzfDisplayWidth.CountAmbiguousAsWide(wide: true, unicode: true);

        Assert.AreEqual("|", FzfAdvancedListSettings.From(options, _ => null).Scrollbar);
        Assert.AreEqual("|", FzfPreviewSettings.From(options, _ => null).Scrollbar);
    }

    [TestMethod]
    public void ATopLine_RepeatsTheTwoColumnLineCharacter()
    {
        using IDisposable wide = FzfDisplayWidth.CountAmbiguousAsWide(wide: true, unicode: true);
        ScreenFrame frame = new(new TerminalSize(10, 3));

        FzfBorderPainter.Paint(frame, new FzfRectangle(0, 0, 10, 3), new FzfBorder(FzfBorderStyle.Sharp, true, default));

        Assert.AreEqual("┌───┐", frame.RowText(0).TrimEnd());
        Assert.AreEqual(2, frame[0, 0].Width);
    }
}
