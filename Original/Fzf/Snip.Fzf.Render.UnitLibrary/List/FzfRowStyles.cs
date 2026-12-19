using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;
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
        (CellStyle text, CellStyle match, FzfTextAttributes overlay) = row.IsCurrent ? Current(row) : Other(row);
        FzfTextAttributes nth = styles.Nth.Attributes;
        CellAttributes nthAttributes = Merge(Merge(styles.ListText.Attributes, nth), overlay);
        if (row.View.NthCoversWholeLine && nth.HasFlag(FzfTextAttributes.Regular))
        {
            text = text with { Attributes = nthAttributes };
        }

        bool stylesNth = !row.View.NthCoversWholeLine && nth != FzfTextAttributes.None;
        FzfTextAttributes nthOverColours = Merge(nth & ~FzfTextAttributes.Regular, overlay);
        return new FzfRowPalette(text, match, text with { Attributes = nthAttributes }, nthOverColours, stylesNth, row.Settings.Colored);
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

    private static (CellStyle Text, CellStyle Match, FzfTextAttributes Overlay) Current(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        if (!row.Item.IsSelected)
        {
            return (styles.CurrentText, styles.CurrentMatch, styles.NthCurrent.Attributes);
        }

        CellAttributes attributes = Merge(Merge(styles.ListText.Attributes, styles.NthSelected.Attributes), styles.NthCurrent.Attributes);
        FzfTextAttributes overlay = Merge(styles.NthSelected.Attributes, styles.NthCurrent.Attributes);
        return (styles.CurrentText with { Attributes = attributes }, styles.CurrentMatch, overlay);
    }

    private static (CellStyle Text, CellStyle Match, FzfTextAttributes Overlay) Other(FzfListRow row)
    {
        FzfStyles styles = row.Styles;
        (CellStyle text, CellStyle match, FzfTextAttributes overlay) = row.Item.IsSelected
            ? (styles.SelectedText, styles.SelectedMatch, styles.NthSelected.Attributes)
            : (styles.ListText, styles.Match, FzfTextAttributes.None);
        return IsAlternate(row)
            ? (WithBackground(text, styles.AltBackground), WithBackground(match, styles.AltBackground), overlay)
            : (text, match, overlay);
    }
}
