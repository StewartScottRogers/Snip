using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections.Inline;

/// <summary>
/// Draws what is around the lines of the <c>inline</c> sections, over the list's border, as fzf 0.76.0's
/// <c>placeInlineStack</c> (<c>src/terminal.go</c>, MIT) does: the border's sides beside the lines and, for the outermost
/// section, the border line next to it in the section's border colours; then the separator line on the list's side, joined
/// to the border's sides, with the section's label on it.
/// </summary>
/// <param name="settings">The labels and the character set.</param>
/// <param name="listSettings">The list options, whose ellipsis, tab stop and colour switch labels share.</param>
/// <param name="styles">The theme's styles.</param>
internal sealed class FzfInlineSectionPainter(FzfSectionBorderSettings settings, FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>Draws the frames of the inline sections that have lines; paint the list's border before it.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
        foreach (FzfInlineSection inline in layout.InlineSections)
        {
            if (inline.Section.Content.Height > 0)
            {
                PaintSectionFrame(frame, layout.List, inline);
                PaintSeparator(frame, layout.List, inline);
            }
        }
    }

    /// <summary>
    /// The style of the list's label: on a border line that an inline section is next to, over that section's border
    /// background, as at the end of fzf's <c>resizeWindows</c>. A section without lines counts too.
    /// </summary>
    /// <param name="layout">The screen's layout.</param>
    /// <param name="onBottomLine">Whether the label is on the border's bottom line.</param>
    /// <returns>The style.</returns>
    public CellStyle ListLabelStyle(FzfScreenLayout layout, bool onBottomLine)
    {
        FzfInlineSection? adjacent = layout.InlineSections.FirstOrDefault(inline => inline.IsOutermost && inline.OnTop != onBottomLine);
        return adjacent is null ? styles.ListLabel : styles.ListLabel with { Background = BorderStyleOf(adjacent.Role).Background };
    }

    /// <summary>fzf's <c>PaintSectionFrame</c>.</summary>
    private void PaintSectionFrame(ScreenFrame frame, FzfSection list, FzfInlineSection inline)
    {
        FzfBorder border = BorderOf(list, inline);
        FzfRectangle content = inline.Section.Content;
        FzfBorderPainter.PaintVerticalSides(frame, list.Window, border, content.Top, content.Top + content.Height - 1);
        if (inline.IsOutermost && inline.OnTop)
        {
            FzfBorderPainter.PaintTopLine(frame, list.Window, border);
        }
        else if (inline.IsOutermost)
        {
            FzfBorderPainter.PaintBottomLine(frame, list.Window, border);
        }
    }

    /// <summary>
    /// fzf's <c>DrawHSeparator</c> and the label on it. The line is the border's bottom character above the list and its top
    /// character below it, so that a block border's separator is always nearest the list.
    /// </summary>
    private void PaintSeparator(ScreenFrame frame, FzfSection list, FzfInlineSection inline)
    {
        FzfBorder border = BorderOf(list, inline);
        FzfBorderGlyphs glyphs = FzfBorderGlyphs.For(border.Style, border.Unicode);
        FzfRectangle section = inline.Section.Window;
        int row = inline.OnTop ? section.Top + section.Height - 1 : section.Top;
        FzfBorderPainter.PaintHorizontalLine(frame, list.Window, row, inline.OnTop ? glyphs.Bottom : glyphs.Top, (glyphs.LeftMid, glyphs.RightMid), border);
        FzfBorderPainter.PaintLabelOnRow(frame, list.Window, row, LabelOf(inline.Role).On(LabelStyleOf(inline.Role), listSettings));
    }

    private FzfBorder BorderOf(FzfSection list, FzfInlineSection inline) => new(list.Border, settings.Unicode, BorderStyleOf(inline.Role));

    private CellStyle BorderStyleOf(FzfInlineRole role) => role == FzfInlineRole.Footer ? styles.FooterBorder : styles.HeaderBorder;

    private CellStyle LabelStyleOf(FzfInlineRole role) => role == FzfInlineRole.Footer ? styles.FooterLabel : styles.HeaderLabel;

    /// <summary>The section's label; header lines have none.</summary>
    private FzfSectionLabel LabelOf(FzfInlineRole role) => role switch
    {
        FzfInlineRole.Header => settings.HeaderLabel,
        FzfInlineRole.Footer => settings.FooterLabel,
        _ => FzfSectionLabel.None,
    };
}
