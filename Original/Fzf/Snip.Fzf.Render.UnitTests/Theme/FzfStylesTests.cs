using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.FzfStylesMeasured;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// <see cref="FzfStyles"/> pins every element's style for each colour setting measured on fzf 0.76.0's screen; the
/// command, date and which elements were on screen are in <see cref="FzfStylesMeasured"/>.
/// </summary>
[TestClass]
public sealed class FzfStylesTests
{
    /// <summary>The <c>16</c> scheme: the default below 256 colours (measured under <c>TERM=xterm</c>) and <c>--color=16</c>.</summary>
    private static readonly FzfStyles Default16 = Dark256 with
    {
        Prompt = Style(Ansi(4), A.Bold),
        Match = Style(Ansi(2)),
        SelectedMatch = Style(Ansi(2)),
        Pointer = Style(Ansi(1), Ansi(8), A.Bold),
        PointerBlank = Style(Default, Ansi(8)),
        Gutter = Style(Ansi(8)),
        AltPointerBlank = Style(Default, Ansi(8)),
        AltGutter = Style(Ansi(8)),
        Marker = Style(Ansi(5)),
        CurrentText = Style(Ansi(15), Ansi(8), A.Bold),
        CurrentMatch = Style(Ansi(10), Ansi(8), A.Bold),
        CurrentPointer = Style(Ansi(1), Ansi(8), A.Bold),
        CurrentPointerBlank = Style(Default, Ansi(8)),
        CurrentMarker = Style(Ansi(5), Ansi(8)),
        CurrentMarkerBlank = Style(Default, Ansi(8)),
        Spinner = Style(Ansi(2), A.Bold),
        Info = Style(Ansi(3)),
        Separator = Style(Default, A.Dim),
        Scrollbar = Style(Default, A.Dim),
        GapLine = Style(Default, A.Dim),
        Border = Style(Default, A.Dim),
        BorderLabel = Style(Default),
        PreviewLabel = Style(Default),
        PreviewBorder = Style(Default, A.Dim),
        PreviewScrollbar = Style(Default, A.Dim),
        PreviewSpinner = Style(Ansi(2), A.Bold),
        ListLabel = Style(Default),
        ListBorder = Style(Default, A.Dim),
        InputBorder = Style(Default, A.Dim),
        InputLabel = Style(Default),
        Header = Style(Ansi(6)),
        HeaderBorder = Style(Default, A.Dim),
        HeaderLabel = Style(Default),
        Footer = Style(Ansi(6)),
        FooterBorder = Style(Default, A.Dim),
        FooterLabel = Style(Default),
    };

    /// <summary>No colour: <c>--color=bw</c>, <c>--no-color</c> and <c>NO_COLOR</c> all measured the same screen.</summary>
    private static readonly FzfStyles NoColour = Default16 with
    {
        Prompt = Style(Default, A.Bold),
        Match = Style(Default),
        SelectedMatch = Style(Default),
        Pointer = Style(Default, A.Bold),
        PointerBlank = Style(Default),
        Gutter = Style(Default, A.Dim),
        AltPointerBlank = Style(Default),
        AltGutter = Style(Default, A.Dim),
        Marker = Style(Default),
        CurrentText = Style(Default, A.Bold | A.Reverse),
        CurrentMatch = Style(Default, A.Bold | A.Underline | A.Reverse),
        CurrentPointer = Style(Default, A.Bold),
        CurrentPointerBlank = Style(Default),
        CurrentMarker = Style(Default),
        CurrentMarkerBlank = Style(Default),
        Spinner = Style(Default, A.Bold),
        Info = Style(Default),
        PreviewSpinner = Style(Default, A.Bold),
        Header = Style(Default),
        Footer = Style(Default),
        NthCurrent = new FzfColorAttribute(FzfColor.Undefined, FzfTextAttributes.Bold | FzfTextAttributes.Reverse),
    };

    [TestMethod]
    public void From_DefaultOn256Colours_IsTheDarkScheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256);

        Assert.AreEqual(Dark256, styles);
    }

    [TestMethod]
    public void From_DefaultOnTrueColour_IsTheDarkScheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.TrueColour);

        Assert.AreEqual(Dark256, styles);
    }

    [TestMethod]
    public void From_ColorDarkOn16Colours_IsTheDarkScheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Basic16, "--color=dark");

        Assert.AreEqual(Dark256, styles);
    }

    [TestMethod]
    public void From_DefaultOn16Colours_IsThe16Scheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Basic16);

        Assert.AreEqual(Default16, styles);
    }

    [TestMethod]
    public void From_DefaultWithNoColourDepth_IsThe16Scheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.None);

        Assert.AreEqual(Default16, styles);
    }

    [TestMethod]
    public void From_Color16On256Colours_IsThe16Scheme()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--color=16");

        Assert.AreEqual(Default16, styles);
    }

    [TestMethod]
    public void From_ColorLight_IsTheLightScheme()
    {
        FzfStyles expected = Dark256 with
        {
            Prompt = Style(Ansi(25), A.Bold),
            Match = Style(Ansi(66)),
            SelectedMatch = Style(Ansi(66)),
            Pointer = Style(Ansi(161), Ansi(251), A.Bold),
            PointerBlank = Style(Default, Ansi(251)),
            Gutter = Style(Ansi(251)),
            AltPointerBlank = Style(Default, Ansi(251)),
            AltGutter = Style(Ansi(251)),
            CurrentText = Style(Ansi(237), Ansi(251), A.Bold),
            CurrentMatch = Style(Ansi(23), Ansi(251), A.Bold),
            CurrentPointer = Style(Ansi(161), Ansi(251), A.Bold),
            CurrentPointerBlank = Style(Default, Ansi(251)),
            CurrentMarker = Style(Ansi(168), Ansi(251)),
            CurrentMarkerBlank = Style(Default, Ansi(251)),
            Spinner = Style(Ansi(65), A.Bold),
            Info = Style(Ansi(101)),
            Separator = Style(Ansi(145)),
            Scrollbar = Style(Ansi(145)),
            GapLine = Style(Ansi(145)),
            Border = Style(Ansi(145)),
            BorderLabel = Style(Ansi(59)),
            PreviewLabel = Style(Ansi(59)),
            PreviewBorder = Style(Ansi(145)),
            PreviewScrollbar = Style(Ansi(145)),
            PreviewSpinner = Style(Ansi(65), A.Bold),
            ListLabel = Style(Ansi(59)),
            ListBorder = Style(Ansi(145)),
            InputBorder = Style(Ansi(145)),
            InputLabel = Style(Ansi(59)),
            Header = Style(Ansi(31)),
            HeaderBorder = Style(Ansi(145)),
            HeaderLabel = Style(Ansi(59)),
            Footer = Style(Ansi(31)),
            FooterBorder = Style(Ansi(145)),
            FooterLabel = Style(Ansi(59)),
        };

        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--color=light");

        Assert.AreEqual(expected, styles);
    }

    [TestMethod]
    public void From_ColorBw_DrawsWithAttributesOnly()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--color=bw");

        Assert.AreEqual(NoColour, styles);
    }

    [TestMethod]
    public void From_NoColorOption_DrawsWithAttributesOnly()
    {
        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--no-color");

        Assert.AreEqual(NoColour, styles);
    }

    [TestMethod]
    public void From_NoColorVariable_DrawsWithAttributesOnly()
    {
        FzfStyles styles = StylesWithNoColor("1", TerminalColourDepth.Extended256);

        Assert.AreEqual(NoColour, styles);
    }

    [TestMethod]
    public void From_NoBold_DropsTheBoldOfTheDefaults()
    {
        FzfStyles expected = Dark256 with
        {
            Prompt = Style(Ansi(110)),
            Query = Style(Default),
            DisabledQuery = Style(Default),
            Pointer = Style(Ansi(161), Ansi(236)),
            CurrentText = Style(Ansi(254), Ansi(236)),
            CurrentMatch = Style(Ansi(151), Ansi(236)),
            CurrentPointer = Style(Ansi(161), Ansi(236)),
            Spinner = Style(Ansi(148)),
            PreviewSpinner = Style(Ansi(148)),
            NthCurrent = FzfColorAttribute.Undefined,
        };

        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--no-bold");

        Assert.AreEqual(expected, styles);
    }

    /// <remarks>
    /// Measured on 2026-12-21 as <see cref="FzfStylesMeasured"/> says: with <c>--black</c> cells are drawn on ANSI black (0),
    /// before or after <c>--color=bg:1</c> or <c>--color=bw</c>, and with <c>--no-color</c>; a later <c>--no-black</c> undoes it.
    /// </remarks>
    [TestMethod]
    [DataRow("--black")]
    [DataRow("--no-black", "--black")]
    [DataRow("--black", "--color=bg:1")]
    [DataRow("--color=bg:1", "--black")]
    [DataRow("--black", "--color=bw")]
    [DataRow("--color=bw", "--black")]
    [DataRow("--black", "--no-color")]
    public void From_Black_DrawsOnAnsiBlack(params string[] arguments) =>
        Assert.AreEqual(Ansi(0), StylesOf(TerminalColourDepth.Extended256, arguments).ListText.Background);

    [TestMethod]
    public void From_BoldAfterNoBoldAndNoBlackAfterBlack_IsTheDefault() =>
        Assert.AreEqual(Dark256, StylesOf(TerminalColourDepth.Extended256, "--no-bold", "--bold", "--black", "--no-black"));

    [TestMethod]
    public void From_RgbColoursOn16Colours_KeepsThemRgb()
    {
        TerminalColour red = TerminalColour.FromRgb(0xff, 0, 0);
        TerminalColour green = TerminalColour.FromRgb(0, 0xff, 0);
        TerminalColour blue = TerminalColour.FromRgb(0, 0, 0xff);
        FzfStyles expected = Default16 with
        {
            ListText = Style(red),
            SelectedText = Style(red),
            Match = Style(green),
            SelectedMatch = Style(green),
            Pointer = Style(Ansi(1), blue, A.Bold),
            PointerBlank = Style(red, blue),
            Gutter = Style(blue),
            AltPointerBlank = Style(red, blue),
            AltGutter = Style(blue),
            CurrentText = Style(Ansi(15), blue, A.Bold),
            CurrentMatch = Style(Ansi(10), blue, A.Bold),
            CurrentPointer = Style(Ansi(1), blue, A.Bold),
            CurrentPointerBlank = Style(red, blue),
            CurrentMarker = Style(Ansi(5), blue),
            CurrentMarkerBlank = Style(red, blue),
            PreviewText = Style(red),
        };

        FzfStyles styles = StylesOf(TerminalColourDepth.Basic16, "--color=fg:#ff0000,hl:#00ff00,bg+:#0000ff");

        Assert.AreEqual(expected, styles);
    }

    [TestMethod]
    public void From_TwoColorOptions_MergesTheSecondOverTheFirst()
    {
        FzfStyles expected = Dark256 with
        {
            Prompt = Style(Ansi(3), A.Bold),
            ListText = Style(Ansi(1)),
            SelectedText = Style(Ansi(1)),
            Match = Style(Ansi(4), A.Underline),
            SelectedMatch = Style(Ansi(4), A.Underline),
            PointerBlank = Style(Ansi(1), Ansi(236)),
            AltPointerBlank = Style(Ansi(1), Ansi(236)),
            CurrentPointerBlank = Style(Ansi(1), Ansi(236)),
            CurrentMarkerBlank = Style(Ansi(1), Ansi(236)),
            Info = Style(Ansi(5)),
            PreviewText = Style(Ansi(1)),
        };

        FzfStyles styles = StylesOf(TerminalColourDepth.Extended256, "--color=fg:1,hl:2,prompt:3:bold", "--color=hl:4:underline,info:5");

        Assert.AreEqual(expected, styles);
    }

    [TestMethod]
    public void Resolve_NullTheme_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfStyles.Resolve(null!, TerminalColourDepth.Extended256, FzfStyleSettings.Default));
    }

    [TestMethod]
    public void Resolve_NullSettings_Throws()
    {
        FzfTheme theme = new(null, FzfColorTheme.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => FzfStyles.Resolve(theme, TerminalColourDepth.Extended256, null!));
    }
}
