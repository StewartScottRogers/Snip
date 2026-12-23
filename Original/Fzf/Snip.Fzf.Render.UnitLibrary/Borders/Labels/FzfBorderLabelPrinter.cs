using Snip.Fzf.Render.List;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders.Labels;

/// <summary>
/// A border label's first line, printed as fzf 0.76.0's <c>ansiLabelPrinter</c> (<c>src/terminal.go</c>, MIT) prints it:
/// its colour codes over the label's style, its tabs as spaces to the next tab stop counted from the label's start, and
/// one wider than its border cut, behind the ellipsis only when it has no colours or tabs.
/// </summary>
/// <param name="label">The label.</param>
internal sealed class FzfBorderLabelPrinter(FzfBorderLabel label)
{
    private readonly FzfLabelText text = FzfLabelText.Parse(
        label.Text,
        FzfListSettings.Default with { Ellipsis = label.Ellipsis, Tabstop = label.Tabstop, Colored = label.Colored });

    /// <summary>The columns the whole label takes.</summary>
    public int Width => text.Width;

    /// <summary>Prints the label on a row of <paramref name="frame"/>, running past its border's edge as fzf's terminal lets it.</summary>
    /// <param name="frame">The frame to draw in.</param>
    /// <param name="row">The row, from zero.</param>
    /// <param name="column">The column the label starts in, from zero; may be negative.</param>
    /// <param name="limit">The columns the label is cut to, not negative.</param>
    public void Print(ScreenFrame frame, int row, int column, int limit)
    {
        ScreenFrame line = new(new TerminalSize(limit, 1));
        FzfRowWriter writer = new(line, 0, 0, limit);
        text.Write(writer, limit, label.Style);
        for (int index = 0; index < writer.Column; index++)
        {
            ScreenCell cell = line[0, index];
            column = FrameText.Print(frame, row, column, cell.Grapheme, cell.Style);
        }
    }
}
