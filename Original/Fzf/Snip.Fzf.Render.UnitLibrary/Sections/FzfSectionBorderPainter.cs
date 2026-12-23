using Snip.Fzf.Options.Typed.Border;
using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Sections.Inline;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws the borders and labels around the list, input, header, header lines and footer sections, each in its section's
/// colours. Header lines have no label of their own, as in fzf 0.76.0. An <c>inline</c> section has no border of its own: it
/// is framed inside the list's border, by <see cref="PaintList"/>.
/// </summary>
/// <param name="settings">The sections' labels and the character set.</param>
/// <param name="listSettings">The list options, whose ellipsis, tab stop and colour switch labels share.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfSectionBorderPainter(FzfSectionBorderSettings settings, FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>
    /// Draws the list's border, the separators, labels and frame colours of the <c>inline</c> sections inside it, then the
    /// list's label. Nothing without a list border.
    /// </summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    /// <param name="listLabel">The list's label (<c>--list-label</c>).</param>
    public void PaintList(ScreenFrame frame, FzfScreenLayout layout, FzfSectionLabel listLabel)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        FzfRectangle window = layout.List.Window;
        FzfInlineSectionPainter inline = new(settings, listSettings, styles);
        FzfBorderPainter.Paint(frame, window, new FzfBorder(layout.List.Border, settings.Unicode, styles.ListBorder));
        inline.Paint(frame, layout);
        FzfBorderPainter.PaintLabel(frame, window, layout.List.Border, listLabel.On(inline.ListLabelStyle(layout, listLabel.Position.Bottom), listSettings));
    }

    /// <summary>Draws the other sections' borders; paint the sections' content after it, since that runs over the space beside a right side.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        PaintBorder(frame, layout.Input, styles.InputBorder, settings.InputLabel, styles.InputLabel);
        BlankBesideInput(frame, layout);
        PaintBorder(frame, layout.Header, styles.HeaderBorder, settings.HeaderLabel, styles.HeaderLabel);
        PaintBorder(frame, layout.HeaderLines, styles.HeaderBorder, FzfSectionLabel.None, styles.HeaderLabel);
        PaintBorder(frame, layout.Footer, styles.FooterBorder, settings.FooterLabel, styles.FooterLabel);
    }

    /// <summary>
    /// The columns left of an input without a border, under the list border's left side, blank on the input's background: fzf's
    /// "small box on the left to erase the residue" in <c>resizeWindows</c>. On a low screen it blanks list border too.
    /// </summary>
    private void BlankBesideInput(ScreenFrame frame, FzfScreenLayout layout)
    {
        if (layout.Input is { Border: FzfBorderStyle.None } input && layout.List.Border.HasLeft())
        {
            CellStyle blank = new(TerminalColour.Default, styles.Query.Background, CellAttributes.None);
            for (int row = input.Window.Top; row < input.Window.Top + input.Window.Height; row++)
            {
                FrameText.Print(frame, row, input.Window.Left, new string(' ', FzfBorderEdges.SideColumns), blank);
            }
        }
    }

    private void PaintBorder(ScreenFrame frame, FzfSection? section, CellStyle borderStyle, FzfSectionLabel label, CellStyle labelStyle)
    {
        if (section is not null)
        {
            FzfBorderPainter.Paint(frame, section.Window, new FzfBorder(section.Border, settings.Unicode, borderStyle, label.On(labelStyle, listSettings)));
        }
    }
}
