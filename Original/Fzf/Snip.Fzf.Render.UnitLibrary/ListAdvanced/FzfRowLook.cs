using Snip.Fzf.Options.Typed.Theme;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.ListAdvanced;

/// <summary>What a result's lines look like, as fzf 0.76.0's <c>printItem</c> chooses it (<c>src/terminal.go</c>, MIT).</summary>
/// <param name="Label">The pointer or the jump label; empty for the gutter.</param>
/// <param name="Palette">The styles of the text's stretches.</param>
/// <param name="Text">The style of the text outside them.</param>
/// <param name="WrapSign">The wrap sign's style.</param>
/// <param name="Highlight">What fills the rest of each line, or <see langword="null"/> when it is left plain.</param>
internal sealed record FzfRowLook(string Label, FzfRowPalette Palette, CellStyle Text, CellStyle WrapSign, CellStyle? Highlight)
{
    /// <summary>The look of <paramref name="row"/>.</summary>
    /// <param name="row">The result.</param>
    /// <param name="isMatched">Whether the query matches it.</param>
    /// <param name="isJumping">Whether fzf waits for a jump label.</param>
    /// <param name="settings">The list options.</param>
    /// <returns>The look.</returns>
    public static FzfRowLook Of(FzfListRow row, bool isMatched, bool isJumping, FzfAdvancedListSettings settings)
    {
        (FzfRowPalette palette, CellStyle? highlight) = isJumping ? Jumping(row, settings) : (FzfRowStyles.PaletteOf(row), FzfRowStyles.HighlightOf(row));
        string pointer = row.IsCurrent ? settings.List.Pointer : string.Empty;
        string label = isJumping ? FzfJumpStripe.LabelOf(row.Index, settings) : pointer;
        CellStyle wrapSign = palette.Base with { Attributes = palette.Base.Attributes | CellAttributes.Dim };
        if (isMatched)
        {
            return new FzfRowLook(label, palette, palette.Base, wrapSign, highlight);
        }

        FzfColorAttribute nomatch = row.Styles.Nomatch;
        CellStyle text = WithForeground(palette.Base, nomatch);
        CellStyle nthBase = WithForeground(palette.NthBase, nomatch);

        // fzf lays only nomatch's attributes under --ansi colours; their unset foreground shows the line's own.
        FzfRowPalette unmatched = palette with
        {
            Base = palette.Base with { Attributes = text.Attributes },
            NthBase = nthBase,
            Stripped = palette.Stripped with
            {
                Text = FzfStrippedStyles.After(palette.Stripped.Text, nomatch.Attributes, text),
                Nth = FzfStrippedStyles.After(palette.Stripped.Nth, nomatch.Attributes, nthBase),
            },
        };
        return new FzfRowLook(label, unmatched, text, wrapSign, highlight);
    }

    private static (FzfRowPalette Palette, CellStyle? Highlight) Jumping(FzfListRow row, FzfAdvancedListSettings settings)
    {
        FzfStyles styles = row.Styles;
        FzfListRow unstriped = row with { Styles = styles with { AltBackground = FzfColorAttribute.Undefined } };
        FzfRowPalette palette = FzfRowStyles.PaletteOf(unstriped);
        CellStyle? highlight = FzfRowStyles.HighlightOf(unstriped);
        if (row.IsCurrent || !FzfJumpStripe.IsStriped(row.Index, settings, styles))
        {
            return (palette, highlight);
        }

        CellStyle text = FzfJumpStripe.On(palette.Base, styles);
        CellStyle match = FzfJumpStripe.On(palette.Match, styles);
        CellStyle nthBase = palette.NthBase with { Background = text.Background };
        FzfTextAttributes stripe = styles.AltBackground.Attributes;
        FzfRowPalette striped = palette with
        {
            Base = text,
            Match = match,
            NthBase = nthBase,
            Stripped = new FzfStrippedStyles(
                FzfStrippedStyles.After(palette.Stripped.Text, stripe, text),
                FzfStrippedStyles.After(palette.Stripped.Nth, FzfTextAttributes.None, nthBase),
                FzfStrippedStyles.After(palette.Stripped.Match, stripe, match)),
        };
        return (striped, settings.List.HighlightLine ? FzfJumpStripe.On(styles.SelectedText, styles) : null);
    }

    /// <summary><c>ColorPair.WithFg</c>: the colour as the foreground when it is set, and its attributes merged in.</summary>
    private static CellStyle WithForeground(CellStyle style, FzfColorAttribute foreground) => style with
    {
        Foreground = foreground.Color.IsDefined ? ThemeStyleConversion.ToTerminalColour(foreground.Color) : style.Foreground,
        Attributes = FzfStyleMerge.Merge(style.Attributes, foreground.Attributes),
    };
}
