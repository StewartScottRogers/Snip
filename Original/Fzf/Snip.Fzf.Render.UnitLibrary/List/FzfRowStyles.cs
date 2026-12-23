using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
using static Snip.Fzf.Render.List.FzfStrippedStyles;
using static Snip.Fzf.Render.List.FzfStyleMerge;

namespace Snip.Fzf.Render.List;

/// <summary>The styles of a list line's parts, as fzf 0.76.0's <c>printItem</c> and <c>printHighlighted</c> choose them (<c>src/terminal.go</c>, MIT).</summary>
internal static class FzfRowStyles
{
    /// <summary>What the window prints plain text in (<c>Print</c>): the default colour on the list's background, no attributes.</summary>
    public static CellStyle Plain(FzfStyles styles) => new(TerminalColour.Default, styles.ListText.Background, CellAttributes.None);

    /// <summary>
    /// Whether the line takes the <c>alt-bg</c> colours: every other line when <c>alt-bg</c> is set, unless it is marked and
    /// <c>selected-bg</c> differs from the list's background.
    /// </summary>
    public static bool IsAlternate(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        bool selectedBackground = row.Item.IsSelected && styles.SelectedText.Background != styles.ListText.Background;
        return !selectedBackground && styles.AltBackground.Color.IsDefined && row.Index % 2 == 1;
    }

    /// <summary>The styles the line's text is drawn in.</summary>
    public static FzfRowPalette PaletteOf(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        (CellStyle text, CellStyle match, FzfTextAttributes overlay, bool stripsText, bool stripsMatch) = row.IsCurrent ? Current(row) : Other(row);
        FzfTextAttributes nth = styles.Nth.Attributes;
        CellAttributes nthAttributes = Merge(Merge(styles.ListText.Attributes, nth), overlay);
        bool stripsNth = MergeStrip(MergeStrip(styles.Stripping.ListText, nth), overlay);
        if (row.View.NthCoversWholeLine && nth.HasFlag(FzfTextAttributes.Regular))
        {
            text = text with { Attributes = nthAttributes };
            stripsText = stripsNth;
        }

        bool stylesNth = !row.View.NthCoversWholeLine && nth != FzfTextAttributes.None;
        FzfTextAttributes nthOverColours = Merge(nth & ~FzfTextAttributes.Regular, overlay);
        CellStyle nthBase = text with { Attributes = nthAttributes };
        return new FzfRowPalette(text, match, nthBase, nthOverColours, stylesNth, row.Settings.Colored)
        {
            Stripped = new FzfStrippedStyles(When(stripsText, text), When(stripsNth, nthBase), When(stripsMatch, match)),
        };
    }

    /// <summary>What fills the rest of the line under <c>--highlight-line</c>, or <see langword="null"/> when it is left plain.</summary>
    public static CellStyle? HighlightOf(FzfListRow row)
    {
        bool alternate = IsAlternate(row);
        if (!row.Settings.HighlightLine || !(row.IsCurrent || row.Item.IsSelected || alternate))
        {
            return null;
        }

        FzfStyles styles = row.Styles;
        return row.IsCurrent ? styles.CurrentText : alternate ? WithBackground(styles.SelectedText, styles.AltBackground) : styles.SelectedText;
    }

    private static LineLook Current(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        FzfColourStripping stripping = styles.Stripping;
        if (!row.Item.IsSelected)
        {
            return new LineLook(styles.CurrentText, styles.CurrentMatch, styles.NthCurrent.Attributes, stripping.CurrentText, stripping.CurrentMatch);
        }

        CellAttributes attributes = Merge(Merge(styles.ListText.Attributes, styles.NthSelected.Attributes), styles.NthCurrent.Attributes);
        bool stripsText = MergeStrip(MergeStrip(stripping.ListText, styles.NthSelected.Attributes), styles.NthCurrent.Attributes);
        FzfTextAttributes overlay = Merge(styles.NthSelected.Attributes, styles.NthCurrent.Attributes);
        return new LineLook(styles.CurrentText with { Attributes = attributes }, styles.CurrentMatch, overlay, stripsText, stripping.CurrentMatch);
    }

    private static LineLook Other(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        FzfColourStripping stripping = styles.Stripping;
        LineLook look = row.Item.IsSelected
            ? new LineLook(styles.SelectedText, styles.SelectedMatch, styles.NthSelected.Attributes, stripping.SelectedText, stripping.SelectedMatch)
            : new LineLook(styles.ListText, styles.Match, FzfTextAttributes.None, stripping.ListText, stripping.Match);
        if (!IsAlternate(row))
        {
            return look;
        }

        FzfColorAttribute alternate = styles.AltBackground;
        return look with
        {
            Text = WithBackground(look.Text, alternate),
            Match = WithBackground(look.Match, alternate),
            StripsText = MergeStrip(look.StripsText, alternate.Attributes),
            StripsMatch = MergeStrip(look.StripsMatch, alternate.Attributes),
        };
    }

    /// <summary>The styles <c>printItem</c> passes on for a line, the attributes over its <c>--nth</c> fields, and whether its text and its match strip <c>--ansi</c> colours.</summary>
    private readonly record struct LineLook(CellStyle Text, CellStyle Match, FzfTextAttributes Overlay, bool StripsText, bool StripsMatch);
}
