using Snip.Fzf.Options;
using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.Theme.ThemeStyleConversion;
using E = Snip.Fzf.Options.Typed.Theme.FzfThemeElement;

namespace Snip.Fzf.Render.Theme;

/// <summary>
/// Every style fzf 0.76.0 draws its finder with, resolved from the colour theme: its <c>tui.Col*</c> colour pairs as
/// <c>tui.InitTheme</c> and <c>initPalette</c> leave them (src/tui/tui.go, MIT). Each section renderer takes the
/// styles it draws with from here.
/// </summary>
public sealed record FzfStyles
{
    /// <summary>The prompt (<c>ColPrompt</c>).</summary>
    public required CellStyle Prompt { get; init; }

    /// <summary>The text of a list line (<c>ColNormal</c>).</summary>
    public required CellStyle ListText { get; init; }

    /// <summary>The text of a selected line (<c>ColSelected</c>).</summary>
    public required CellStyle SelectedText { get; init; }

    /// <summary>The query (<c>ColInput</c>).</summary>
    public required CellStyle Query { get; init; }

    /// <summary>The ghost text of an empty query (<c>ColGhost</c>).</summary>
    public required CellStyle Ghost { get; init; }

    /// <summary>The query while search is disabled (<c>ColDisabled</c>).</summary>
    public required CellStyle DisabledQuery { get; init; }

    /// <summary>The matched text of a list line (<c>ColMatch</c>).</summary>
    public required CellStyle Match { get; init; }

    /// <summary>The matched text of a selected line (<c>ColSelectedMatch</c>).</summary>
    public required CellStyle SelectedMatch { get; init; }

    /// <summary>The pointer beside a line that is not the current one (<c>ColPointer</c>).</summary>
    public required CellStyle Pointer { get; init; }

    /// <summary>The blank in the pointer column of a line (<c>ColPointerEmpty</c>).</summary>
    public required CellStyle PointerBlank { get; init; }

    /// <summary>The gutter character of a line (<c>ColPointerEmptyChar</c>).</summary>
    public required CellStyle Gutter { get; init; }

    /// <summary>The blank in the pointer column of every other line (<c>ColAltPointerEmpty</c>).</summary>
    public required CellStyle AltPointerBlank { get; init; }

    /// <summary>The gutter character of every other line (<c>ColAltPointerEmptyChar</c>).</summary>
    public required CellStyle AltGutter { get; init; }

    /// <summary>The marker of a selected line that is not the current one (<c>ColMarker</c>).</summary>
    public required CellStyle Marker { get; init; }

    /// <summary>The text of the current line (<c>ColCurrent</c>).</summary>
    public required CellStyle CurrentText { get; init; }

    /// <summary>The matched text of the current line (<c>ColCurrentMatch</c>).</summary>
    public required CellStyle CurrentMatch { get; init; }

    /// <summary>The pointer of the current line (<c>ColCurrentPointer</c>).</summary>
    public required CellStyle CurrentPointer { get; init; }

    /// <summary>The blank in the current line's pointer column (<c>ColCurrentPointerEmpty</c>).</summary>
    public required CellStyle CurrentPointerBlank { get; init; }

    /// <summary>The marker of the current line when it is selected (<c>ColCurrentMarker</c>).</summary>
    public required CellStyle CurrentMarker { get; init; }

    /// <summary>The blank in the current line's marker column when it is not selected (<c>ColCurrentSelectedEmpty</c>).</summary>
    public required CellStyle CurrentMarkerBlank { get; init; }

    /// <summary>The spinner (<c>ColSpinner</c>).</summary>
    public required CellStyle Spinner { get; init; }

    /// <summary>The match counter (<c>ColInfo</c>).</summary>
    public required CellStyle Info { get; init; }

    /// <summary>The line between the input and the list (<c>ColSeparator</c>).</summary>
    public required CellStyle Separator { get; init; }

    /// <summary>The list's scroll bar (<c>ColScrollbar</c>).</summary>
    public required CellStyle Scrollbar { get; init; }

    /// <summary>The line drawn in a <c>--gap</c> (<c>ColGapLine</c>).</summary>
    public required CellStyle GapLine { get; init; }

    /// <summary>The border around fzf (<c>ColBorder</c>).</summary>
    public required CellStyle Border { get; init; }

    /// <summary>The label on the border around fzf (<c>ColBorderLabel</c>).</summary>
    public required CellStyle BorderLabel { get; init; }

    /// <summary>The preview's label (<c>ColPreviewLabel</c>).</summary>
    public required CellStyle PreviewLabel { get; init; }

    /// <summary>The preview's text (<c>ColPreview</c>).</summary>
    public required CellStyle PreviewText { get; init; }

    /// <summary>The preview's border (<c>ColPreviewBorder</c>).</summary>
    public required CellStyle PreviewBorder { get; init; }

    /// <summary>The preview's scroll bar (<c>ColPreviewScrollbar</c>).</summary>
    public required CellStyle PreviewScrollbar { get; init; }

    /// <summary>The spinner in the preview (<c>ColPreviewSpinner</c>).</summary>
    public required CellStyle PreviewSpinner { get; init; }

    /// <summary>The list section's label (<c>ColListLabel</c>).</summary>
    public required CellStyle ListLabel { get; init; }

    /// <summary>The list section's border (<c>ColListBorder</c>).</summary>
    public required CellStyle ListBorder { get; init; }

    /// <summary>The input section's border (<c>ColInputBorder</c>).</summary>
    public required CellStyle InputBorder { get; init; }

    /// <summary>The input section's label (<c>ColInputLabel</c>).</summary>
    public required CellStyle InputLabel { get; init; }

    /// <summary>The header's text (<c>ColHeader</c>).</summary>
    public required CellStyle Header { get; init; }

    /// <summary>The header section's border (<c>ColHeaderBorder</c>).</summary>
    public required CellStyle HeaderBorder { get; init; }

    /// <summary>The header section's label (<c>ColHeaderLabel</c>).</summary>
    public required CellStyle HeaderLabel { get; init; }

    /// <summary>The footer's text (<c>ColFooter</c>).</summary>
    public required CellStyle Footer { get; init; }

    /// <summary>The footer section's border (<c>ColFooterBorder</c>).</summary>
    public required CellStyle FooterBorder { get; init; }

    /// <summary>The footer section's label (<c>ColFooterLabel</c>).</summary>
    public required CellStyle FooterLabel { get; init; }

    /// <summary>
    /// The <c>nth</c> element as the options left it: the attributes the list renderer lays over the <c>--nth</c>
    /// parts of a line, merged by fzf's rules (<c>regular</c> clears what is under it).
    /// </summary>
    public required FzfColorAttribute Nth { get; init; }

    /// <summary>The current line's resolved attributes before the list text's are merged in, which fzf lays over its <c>--nth</c> parts (<c>NthCurrentAttr</c>).</summary>
    public required FzfColorAttribute NthCurrent { get; init; }

    /// <summary>The <c>selected-fg</c> attributes as the options left them, which fzf lays over a selected line's <c>--nth</c> parts (<c>NthSelectedAttr</c>).</summary>
    public required FzfColorAttribute NthSelected { get; init; }

    /// <summary>The colour and attributes of lines that do not match (<c>nomatch</c>; <c>dim</c> when unset).</summary>
    public required FzfColorAttribute Nomatch { get; init; }

    /// <summary>The background of every other line (<c>alt-bg</c>), unset unless <c>--color</c> sets it.</summary>
    public required FzfColorAttribute AltBackground { get; init; }

    /// <summary>Which list text drops its own <c>--ansi</c> colours (<c>strip</c>); none unless <c>--color</c> says so.</summary>
    public FzfColourStripping Stripping { get; init; }

    /// <summary>
    /// The styles for the theme the options build (with <c>NO_COLOR</c> from <paramref name="readEnvironmentVariable"/>)
    /// on a terminal of <paramref name="depth"/>, with <c>--bold</c> and <c>--black</c> from the options and no section borders.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="readEnvironmentVariable">Gives an environment variable's value, or <see langword="null"/> when it is unset.</param>
    /// <param name="depth">The terminal's colour depth.</param>
    /// <returns>The styles.</returns>
    public static FzfStyles From(FzfOptions options, Func<string, string?> readEnvironmentVariable, TerminalColourDepth depth) =>
        Resolve(FzfTheme.From(options, readEnvironmentVariable), depth, FzfStyleSettings.From(options));

    /// <summary>
    /// Resolves <paramref name="theme"/> as fzf 0.76.0 does: against the base scheme a <c>--color</c>, <c>--no-color</c>
    /// or <c>NO_COLOR</c> chose, or else the terminal's default, which is <c>dark</c> from 256 colours up and <c>16</c>
    /// below (fzf's light renderer picks <c>dark</c> when <c>TERM</c> holds <c>256</c> or <c>tput colors</c> says more
    /// than 16). Colours are not lowered to the depth: fzf sends an RGB colour as RGB to any terminal.
    /// </summary>
    /// <param name="theme">The theme the options built.</param>
    /// <param name="depth">The terminal's colour depth.</param>
    /// <param name="settings">Bold, black and the sections the layout has.</param>
    /// <returns>The styles.</returns>
    public static FzfStyles Resolve(FzfTheme theme, TerminalColourDepth depth, FzfStyleSettings settings)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(settings);
        FzfColorTheme rendererDefault = depth >= TerminalColourDepth.Extended256 ? FzfColorTheme.Dark256 : FzfColorTheme.Default16;
        FzfThemeResolver resolved = FzfThemeResolver.Resolve(theme.Theme, theme.BaseThemeOr(rendererDefault), settings);
        return Palette(resolved);
    }

    private static FzfStyles Palette(FzfThemeResolver t)
    {
        ThemeColour blank = t[E.ListFg].WithAttributes(ThemeColour.Regular);
        E markerBackground = t[E.SelectedBg].Color != t[E.ListBg].Color ? E.SelectedBg : E.ListBg;
        return new FzfStyles
        {
            Prompt = Pair(t[E.Prompt], t[E.InputBg]),
            ListText = Pair(t[E.ListFg], t[E.ListBg]),
            SelectedText = Pair(t[E.SelectedFg], t[E.SelectedBg]),
            Query = Pair(t[E.Input], t[E.InputBg]),
            Ghost = Pair(t[E.Ghost], t[E.InputBg]),
            DisabledQuery = Pair(t[E.Disabled], t[E.InputBg]),
            Match = Pair(t[E.Highlight], t[E.ListBg]),
            SelectedMatch = Pair(t[E.SelectedHighlight], t[E.SelectedBg]),
            Pointer = Pair(t[E.Pointer], t[E.Gutter]),
            PointerBlank = Pair(blank, t[E.Gutter]),
            Gutter = Pair(t[E.Gutter], t[E.ListBg]),
            AltPointerBlank = Pair(blank, t[E.AltGutter]),
            AltGutter = Pair(t[E.AltGutter], t[E.ListBg]),
            Marker = Pair(t[E.Marker], t[markerBackground]),
            CurrentText = Pair(t[E.CurrentFg], t[E.CurrentBg]),
            CurrentMatch = Pair(t[E.CurrentHighlight], t[E.CurrentBg]),
            CurrentPointer = Pair(t[E.Pointer], t[E.CurrentBg]),
            CurrentPointerBlank = Pair(blank, t[E.CurrentBg]),
            CurrentMarker = Pair(t[E.Marker], t[E.CurrentBg]),
            CurrentMarkerBlank = Pair(blank, t[E.CurrentBg]),
            Spinner = Pair(t[E.Spinner], t[E.InputBg]),
            Info = Pair(t[E.Info], t[E.InputBg]),
            Separator = Pair(t[E.Separator], t[E.InputBg]),
            Scrollbar = Pair(t[E.Scrollbar], t[E.ListBg]),
            GapLine = Pair(t[E.GapLine], t[E.ListBg]),
            Border = Pair(t[E.Border], t[E.Bg]),
            BorderLabel = Pair(t[E.Label], t[E.Bg]),
            PreviewLabel = Pair(t[E.PreviewLabel], t[E.PreviewBg]),
            PreviewText = Pair(t[E.PreviewFg], t[E.PreviewBg]),
            PreviewBorder = Pair(t[E.PreviewBorder], t[E.PreviewBg]),
            PreviewScrollbar = Pair(t[E.PreviewScrollbar], t[E.PreviewBg]),
            PreviewSpinner = Pair(t[E.Spinner], t[E.PreviewBg]),
            ListLabel = Pair(t[E.ListLabel], t[E.ListBg]),
            ListBorder = Pair(t[E.ListBorder], t[E.ListBg]),
            InputBorder = Pair(t[E.InputBorder], t[E.InputBg]),
            InputLabel = Pair(t[E.InputLabel], t[E.InputBg]),
            Header = Pair(t[E.Header], t[E.HeaderBg]),
            HeaderBorder = Pair(t[E.HeaderBorder], t[E.HeaderBg]),
            HeaderLabel = Pair(t[E.HeaderLabel], t[E.HeaderBg]),
            Footer = Pair(t[E.Footer], t[E.FooterBg]),
            FooterBorder = Pair(t[E.FooterBorder], t[E.FooterBg]),
            FooterLabel = Pair(t[E.FooterLabel], t[E.FooterBg]),
            Nth = ToColorAttribute(t[E.Nth]),
            NthCurrent = ToColorAttribute(new ThemeColour(FzfColor.Undefined, t.NthCurrentAttributes)),
            NthSelected = ToColorAttribute(new ThemeColour(FzfColor.Undefined, t.NthSelectedAttributes)),
            Nomatch = ToColorAttribute(t[E.Nomatch]),
            AltBackground = ToColorAttribute(t[E.AltBg]),
            Stripping = new FzfColourStripping(
                Strips(t[E.ListFg]),
                Strips(t[E.SelectedFg]),
                Strips(t[E.CurrentFg]),
                Strips(t[E.Highlight]),
                Strips(t[E.SelectedHighlight]),
                Strips(t[E.CurrentHighlight])),
        };
    }

    private static bool Strips(ThemeColour value) => (value.Attributes & (int)FzfTextAttributes.Strip) != 0;
}
