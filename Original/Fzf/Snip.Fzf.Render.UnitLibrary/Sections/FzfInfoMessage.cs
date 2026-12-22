using System.Text;
using Snip.Fzf.Render.List;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Sections;

/// <summary>The info line's text: fzf's counter, cut behind dots, or the output of <c>--info-command</c>, cut as a label.</summary>
/// <param name="counter">The counter text, drawn when there is no label.</param>
/// <param name="label">The command's output, or null without one.</param>
/// <param name="tabstop">The columns between tab stops.</param>
internal sealed class FzfInfoMessage(string counter, FzfLabelText? label, int tabstop)
{
    private const int Dots = 2;

    /// <summary>The columns fzf counts for the uncut text: the counter's length in bytes, or the label's width.</summary>
    public int Length { get; } = label?.Width ?? Encoding.UTF8.GetByteCount(counter);

    /// <summary>The message <paramref name="view"/> shows; a command that printed nothing visible leaves the line empty.</summary>
    public static FzfInfoMessage Of(FzfInfoView view, FzfListSettings settings)
    {
        if (view.CommandOutput is null)
        {
            return new FzfInfoMessage(view.CounterText, null, settings.Tabstop);
        }

        FzfLabelText label = FzfLabelText.Parse(view.CommandOutput, settings);
        return new FzfInfoMessage(string.Empty, label.Width > 0 ? label : null, settings.Tabstop);
    }

    /// <summary>The columns fzf counts for the text cut to <paramref name="maxWidth"/>; a label is counted uncut.</summary>
    public int LengthWithin(int maxWidth) => label?.Width ?? Encoding.UTF8.GetByteCount(Trimmed(maxWidth));

    /// <summary>Draws the text in at most <paramref name="maxWidth"/> columns.</summary>
    public void Write(FzfRowWriter writer, int maxWidth, CellStyle style)
    {
        if (label is null)
        {
            writer.Write(Trimmed(maxWidth), style);
        }
        else
        {
            label.Write(writer, maxWidth, style);
        }
    }

    /// <summary>Draws the text on the right-aligned line, where fzf gives a label a column less than the counter.</summary>
    public void WriteRightAligned(FzfRowWriter writer, int maxWidth, CellStyle style) => Write(writer, label is null ? maxWidth : maxWidth - 1, style);

    /// <summary><c>trimMessage</c>: the text cut to leave room for up to two dots.</summary>
    private string Trimmed(int maxWidth) => Encoding.UTF8.GetByteCount(counter) <= maxWidth
        ? counter
        : FzfSectionText.Fitting(counter, tabstop, maxWidth - Dots) + new string('.', Math.Clamp(maxWidth, 0, Dots));
}
