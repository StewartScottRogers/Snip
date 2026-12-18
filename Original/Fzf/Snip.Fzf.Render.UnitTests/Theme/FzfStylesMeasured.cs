using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using A = Snip.Fzf.Terminal.Model.CellAttributes;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// The styles fzf 0.76.0 draws with, as measured on its screen, and the helpers the theme tests share.
/// </summary>
/// <remarks>
/// Measured on 2026-12-18 with the pinned fzf 0.76.0 (96b2a980, linux_amd64) in WSL under <c>script</c>, 60 columns by
/// 20 rows, 26 input lines (<c>item01</c> to <c>item25</c>, <c>other</c>), keys <c>it</c>, Tab, Ctrl-C:
/// <c>script -q -e -c "stty rows 20 cols 60 -onlcr; env -i TERM=xterm-256color FZF_DEFAULT_OPTS= ./fzf --multi
/// --header=HDR --border --border-label=LBL --preview='echo prev' --preview-label=PL [OPTIONS] &lt; in.txt" /dev/null</c>,
/// each run's bytes replayed through <c>AnsiScreen</c> and each cell's style read. Seen on those screens: the prompt,
/// query, ghost (<c>--ghost=GH</c>) and disabled query (<c>--disabled</c>), the list text and match, the gutter, the
/// current line's pointer, marker, text and match, the header, the info, the separator, the scroll bar, the border and
/// its label, and the preview's text, border and label. The other elements (spinner, footer, section borders and
/// labels, blanks, the selected line, nth, nomatch) are not on those screens and follow fzf's <c>tui.InitTheme</c>.
/// </remarks>
internal static class FzfStylesMeasured
{
    /// <summary>The styles under the default <c>dark</c> scheme on a 256-colour terminal (<c>TERM=xterm-256color</c>).</summary>
    public static FzfStyles Dark256 { get; } = new()
    {
        Prompt = Style(Ansi(110), A.Bold),
        ListText = Style(Default),
        SelectedText = Style(Default),
        Query = Style(Default, A.Bold),
        Ghost = Style(Default, A.Dim),
        DisabledQuery = Style(Default, A.Bold),
        Match = Style(Ansi(108)),
        SelectedMatch = Style(Ansi(108)),
        Pointer = Style(Ansi(161), Ansi(236), A.Bold),
        PointerBlank = Style(Default, Ansi(236)),
        Gutter = Style(Ansi(236)),
        AltPointerBlank = Style(Default, Ansi(236)),
        AltGutter = Style(Ansi(236)),
        Marker = Style(Ansi(168)),
        CurrentText = Style(Ansi(254), Ansi(236), A.Bold),
        CurrentMatch = Style(Ansi(151), Ansi(236), A.Bold),
        CurrentPointer = Style(Ansi(161), Ansi(236), A.Bold),
        CurrentPointerBlank = Style(Default, Ansi(236)),
        CurrentMarker = Style(Ansi(168), Ansi(236)),
        CurrentMarkerBlank = Style(Default, Ansi(236)),
        Spinner = Style(Ansi(148), A.Bold),
        Info = Style(Ansi(144)),
        Separator = Style(Ansi(59)),
        Scrollbar = Style(Ansi(59)),
        GapLine = Style(Ansi(59)),
        Border = Style(Ansi(59)),
        BorderLabel = Style(Ansi(145)),
        PreviewLabel = Style(Ansi(145)),
        PreviewText = Style(Default),
        PreviewBorder = Style(Ansi(59)),
        PreviewScrollbar = Style(Ansi(59)),
        PreviewSpinner = Style(Ansi(148), A.Bold),
        ListLabel = Style(Ansi(145)),
        ListBorder = Style(Ansi(59)),
        InputBorder = Style(Ansi(59)),
        InputLabel = Style(Ansi(145)),
        Header = Style(Ansi(109)),
        HeaderBorder = Style(Ansi(59)),
        HeaderLabel = Style(Ansi(145)),
        Footer = Style(Ansi(109)),
        FooterBorder = Style(Ansi(59)),
        FooterLabel = Style(Ansi(145)),
        Nth = FzfColorAttribute.Undefined,
        NthCurrent = new FzfColorAttribute(FzfColor.Undefined, FzfTextAttributes.Bold),
        NthSelected = FzfColorAttribute.Undefined,
        Nomatch = new FzfColorAttribute(FzfColor.Undefined, FzfTextAttributes.Dim),
        AltBackground = FzfColorAttribute.Undefined,
    };

    /// <summary>The terminal's default colour.</summary>
    public static TerminalColour Default => TerminalColour.Default;

    /// <summary>An ANSI palette colour.</summary>
    /// <param name="index">The palette index.</param>
    /// <returns>The colour.</returns>
    public static TerminalColour Ansi(byte index) => TerminalColour.FromAnsi(index);

    /// <summary>A style on the default background.</summary>
    /// <param name="foreground">The text colour.</param>
    /// <param name="attributes">The attributes.</param>
    /// <returns>The style.</returns>
    public static CellStyle Style(TerminalColour foreground, A attributes = A.None) => new(foreground, Default, attributes);

    /// <summary>A style.</summary>
    /// <param name="foreground">The text colour.</param>
    /// <param name="background">The background colour.</param>
    /// <param name="attributes">The attributes.</param>
    /// <returns>The style.</returns>
    public static CellStyle Style(TerminalColour foreground, TerminalColour background, A attributes = A.None) => new(foreground, background, attributes);

    /// <summary>The styles fzf resolves for <paramref name="arguments"/> on a terminal of <paramref name="depth"/>.</summary>
    /// <param name="depth">The terminal's colour depth.</param>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The styles.</returns>
    public static FzfStyles StylesOf(TerminalColourDepth depth, params string[] arguments) => StylesWithNoColor(null, depth, arguments);

    /// <summary>The styles fzf resolves for <paramref name="arguments"/> with <c>NO_COLOR</c> set to <paramref name="noColor"/>.</summary>
    /// <param name="noColor">The value of <c>NO_COLOR</c>, or <see langword="null"/> when it is unset.</param>
    /// <param name="depth">The terminal's colour depth.</param>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The styles.</returns>
    public static FzfStyles StylesWithNoColor(string? noColor, TerminalColourDepth depth, params string[] arguments) =>
        FzfStyles.From(OptionsOf(arguments), name => name == FzfTheme.NoColorVariable ? noColor : null, depth);

    /// <summary>Parses fzf's options, failing the test on an error.</summary>
    /// <param name="arguments">fzf's options.</param>
    /// <returns>The options.</returns>
    public static FzfOptions OptionsOf(params string[] arguments)
    {
        FzfOptionsParseResult result = FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path));
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }
}
