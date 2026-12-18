using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// <see cref="FzfThemeResolver"/> translates fzf 0.76.0's <c>tui.InitTheme</c>; these pin the rules the measured
/// screens of <see cref="FzfStylesTests"/> do not reach, from the source.
/// </summary>
[TestClass]
public sealed class FzfThemeResolverTests
{
    private static FzfStyles Resolve(FzfStyleSettings settings, params string[] arguments) =>
        FzfStyles.Resolve(FzfTheme.From(OptionsOf(arguments), _ => null), TerminalColourDepth.Extended256, settings);

    private static FzfStyles Resolve(params string[] arguments) => Resolve(FzfStyleSettings.Default, arguments);

    [TestMethod]
    public void Resolve_Black_SetsTheBackgroundToAnsiBlack()
    {
        FzfStyles styles = Resolve(FzfStyleSettings.Default with { Black = true });

        Assert.AreEqual(Style(Ansi(59), Ansi(0)), styles.Border);
        Assert.AreEqual(Style(Default, Ansi(0)), styles.ListText);
        Assert.AreEqual(Style(Ansi(110), Ansi(0), A.Bold), styles.Prompt);
    }

    [TestMethod]
    public void Resolve_BlackWithBackgroundColour_StaysBlack()
    {
        FzfStyles styles = Resolve(FzfStyleSettings.Default with { Black = true }, "--color=bg:4");

        Assert.AreEqual(Style(Ansi(59), Ansi(0)), styles.Border);
    }

    [TestMethod]
    public void Resolve_RegularPrompt_IsNotMadeBold()
    {
        FzfStyles styles = Resolve("--color=prompt:regular,pointer:2:regular");

        Assert.AreEqual(Style(Ansi(110)), styles.Prompt);
        Assert.AreEqual(Style(Ansi(2), Ansi(236)), styles.CurrentPointer);
    }

    [TestMethod]
    public void Resolve_GhostColourWithoutAttributes_DoesNotTakeTheQuerysBold()
    {
        FzfStyles styles = Resolve("--color=ghost:3");

        Assert.AreEqual(Style(Ansi(3)), styles.Ghost);
    }

    [TestMethod]
    public void Resolve_GhostWithAttributes_KeepsThem()
    {
        FzfStyles styles = Resolve("--color=ghost:italic");

        Assert.AreEqual(Style(Default, A.Italic), styles.Ghost);
    }

    [TestMethod]
    public void Resolve_ScrollbarWithoutPreviewBorder_ColoursThePreviewScrollbar()
    {
        FzfStyles styles = Resolve("--color=scrollbar:1");

        Assert.AreEqual(Style(Ansi(1)), styles.Scrollbar);
        Assert.AreEqual(Style(Ansi(1)), styles.PreviewScrollbar);
    }

    [TestMethod]
    public void Resolve_ScrollbarAndPreviewBorder_PreviewScrollbarTakesThePreviewBorder()
    {
        FzfStyles styles = Resolve("--color=scrollbar:1,preview-border:2");

        Assert.AreEqual(Style(Ansi(2)), styles.PreviewBorder);
        Assert.AreEqual(Style(Ansi(2)), styles.PreviewScrollbar);
    }

    [TestMethod]
    public void Resolve_ListBorder_ColoursSeparatorScrollbarAndGapLine()
    {
        FzfStyles styles = Resolve("--color=list-border:3");

        Assert.AreEqual(Style(Ansi(3)), styles.ListBorder);
        Assert.AreEqual(Style(Ansi(3)), styles.Separator);
        Assert.AreEqual(Style(Ansi(3)), styles.Scrollbar);
        Assert.AreEqual(Style(Ansi(3)), styles.GapLine);
        Assert.AreEqual(Style(Ansi(59)), styles.Border);
    }

    [TestMethod]
    public void Resolve_InputBackgroundWithoutInputWindow_TakesTheListBackground()
    {
        FzfStyles styles = Resolve("--color=list-bg:2,input-bg:1");

        Assert.AreEqual(Style(Ansi(110), Ansi(2), A.Bold), styles.Prompt);
        Assert.AreEqual(Style(Ansi(59), Ansi(2)), styles.InputBorder);
    }

    [TestMethod]
    public void Resolve_InputBackgroundWithInputWindow_TakesTheInputBackground()
    {
        FzfStyles styles = Resolve(FzfStyleSettings.Default with { HasInputWindow = true }, "--color=list-bg:2,input-bg:1");

        Assert.AreEqual(Style(Ansi(110), Ansi(1), A.Bold), styles.Prompt);
        Assert.AreEqual(Style(Default, Ansi(1), A.Bold), styles.Query);
    }

    [TestMethod]
    public void Resolve_HeaderBackgroundWithoutHeaderWindow_TakesTheListBackground()
    {
        FzfStyles styles = Resolve("--color=list-bg:2,header-bg:1");

        Assert.AreEqual(Style(Ansi(109), Ansi(2)), styles.Header);
    }

    [TestMethod]
    public void Resolve_HeaderBackgroundWithHeaderWindow_TakesTheHeaderBackground()
    {
        FzfStyles styles = Resolve(FzfStyleSettings.Default with { HasHeaderWindow = true }, "--color=list-bg:2,header-bg:1");

        Assert.AreEqual(Style(Ansi(109), Ansi(1)), styles.Header);
        Assert.AreEqual(Style(Ansi(59), Ansi(1)), styles.HeaderBorder);
    }

    [TestMethod]
    public void Resolve_InlineHeaderAndFooter_TakeTheListBordersColour()
    {
        FzfStyleSettings settings = FzfStyleSettings.Default with { HeaderInline = true, FooterInline = true };

        FzfStyles styles = Resolve(settings, "--color=list-border:3");

        Assert.AreEqual(Style(Ansi(3)), styles.HeaderBorder);
        Assert.AreEqual(Style(Ansi(3)), styles.FooterBorder);
    }

    [TestMethod]
    public void Resolve_SeparateHeaderAndFooter_TakeTheBordersColour()
    {
        FzfStyles styles = Resolve("--color=list-border:3,footer-bg:5");

        Assert.AreEqual(Style(Ansi(59)), styles.HeaderBorder);
        Assert.AreEqual(Style(Ansi(59), Ansi(5)), styles.FooterBorder);
        Assert.AreEqual(Style(Ansi(109), Ansi(5)), styles.Footer);
    }

    [TestMethod]
    public void Resolve_SelectedBackground_DrawsTheMarkerOnIt()
    {
        FzfStyles styles = Resolve("--color=selected-bg:4,selected-fg:1:underline,selected-hl:2");

        Assert.AreEqual(Style(Ansi(168), Ansi(4)), styles.Marker);
        Assert.AreEqual(Style(Ansi(1), Ansi(4), A.Underline), styles.SelectedText);
        Assert.AreEqual(Style(Ansi(2), Ansi(4)), styles.SelectedMatch);
        Assert.AreEqual(new FzfColorAttribute(FzfColor.Undefined, FzfTextAttributes.Underline), styles.NthSelected);
    }

    [TestMethod]
    public void Resolve_ReversedDefaultForeground_DropsTheBackground()
    {
        FzfStyles styles = Resolve("--color=fg+:-1:reverse");

        Assert.AreEqual(Style(Default, A.Bold | A.Reverse), styles.CurrentText);
    }

    [TestMethod]
    public void Resolve_NomatchNthAndAltBackground_ArePassedOn()
    {
        FzfStyles styles = Resolve("--color=nomatch:1:italic,nth:underline,alt-bg:5");

        Assert.AreEqual(new FzfColorAttribute(FzfColor.Ansi(1), FzfTextAttributes.Italic), styles.Nomatch);
        Assert.AreEqual(new FzfColorAttribute(FzfColor.Undefined, FzfTextAttributes.Underline), styles.Nth);
        Assert.AreEqual(FzfColorAttribute.Ansi(5), styles.AltBackground);
    }

    [TestMethod]
    public void Resolve_BorderOverNoColour_KeepsItsColourWithoutDim()
    {
        FzfStyles styles = Resolve("--color=bw,border:2,hl:3");

        Assert.AreEqual(Style(Ansi(2)), styles.Border);
        Assert.AreEqual(Style(Ansi(3)), styles.Match);
    }

    [TestMethod]
    public void Resolve_MatchUnsetOverNoColourBase_IsUnderlined()
    {
        FzfTheme theme = new(FzfColorTheme.NoColor, FzfColorTheme.Empty);

        FzfStyles styles = FzfStyles.Resolve(theme, TerminalColourDepth.Extended256, FzfStyleSettings.Default);

        Assert.AreEqual(Style(Default, A.Underline), styles.Match);
        Assert.AreEqual(Style(Default, A.Dim), styles.Gutter);
    }
}
