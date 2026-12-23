using Snip.Fzf.Render.Borders;
using Snip.Fzf.Render.Layout;
using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Theme;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>
/// Draws the borders and labels around the input, header, header lines and footer sections, each in its section's colours.
/// Header lines have no label of their own, as in fzf 0.76.0. An <c>inline</c> section has no border of its own: its
/// separator inside the list's border is not drawn here.
/// </summary>
/// <param name="settings">The labels and the character set.</param>
/// <param name="listSettings">The list options, whose ellipsis, tab stop and colour switch labels share.</param>
/// <param name="styles">The theme's styles.</param>
public sealed class FzfSectionBorderPainter(FzfSectionBorderSettings settings, FzfListSettings listSettings, FzfStyles styles)
{
    /// <summary>Draws the borders; paint the sections' content after it, since that runs over the space beside a right side.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="layout">The screen's layout.</param>
    public void Paint(ScreenFrame frame, FzfScreenLayout layout)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(layout);
        PaintBorder(frame, layout.Input, styles.InputBorder, settings.InputLabel, styles.InputLabel);
        PaintBorder(frame, layout.Header, styles.HeaderBorder, settings.HeaderLabel, styles.HeaderLabel);
        PaintBorder(frame, layout.HeaderLines, styles.HeaderBorder, FzfSectionLabel.None, styles.HeaderLabel);
        PaintBorder(frame, layout.Footer, styles.FooterBorder, settings.FooterLabel, styles.FooterLabel);
    }

    private void PaintBorder(ScreenFrame frame, FzfSection? section, CellStyle borderStyle, FzfSectionLabel label, CellStyle labelStyle)
    {
        if (section is not null)
        {
            FzfBorderLabel borderLabel = new(label.Text, label.Position, labelStyle, listSettings.Ellipsis) { Tabstop = listSettings.Tabstop, Colored = listSettings.Colored };
            FzfBorderPainter.Paint(frame, section.Window, new FzfBorder(section.Border, settings.Unicode, borderStyle, borderLabel));
        }
    }
}
