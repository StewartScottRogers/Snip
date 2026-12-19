using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Screen;

/// <summary>
/// Collects decoded text into <see cref="StyledRun"/>s for <see cref="SgrParser.Parse(string, CellStyle)"/>:
/// characters and C0 controls are kept, SGR sequences change the style (a new run starts at the next character
/// written in a different style), every other sequence is dropped.
/// </summary>
/// <param name="initialStyle">The style before the first SGR sequence.</param>
internal sealed class SgrRunCollector(CellStyle initialStyle) : IAnsiSequenceReceiver
{
    private readonly List<StyledRun> runs = [];
    private readonly StringBuilder text = new();
    private CellStyle style = initialStyle;
    private CellStyle runStyle = initialStyle;

    /// <summary>Ends the last run and returns them all.</summary>
    /// <returns>The non-empty runs in order.</returns>
    public IReadOnlyList<StyledRun> Finish()
    {
        EndRun();
        return runs;
    }

    /// <inheritdoc/>
    public void Print(Rune rune) => Append(rune.ToString());

    /// <inheritdoc/>
    public void Execute(byte control) => Append(((char)control).ToString());

    /// <inheritdoc/>
    public void EscapeSequence(string intermediates, char final)
    {
    }

    /// <inheritdoc/>
    public void ControlSequence(ControlSequence sequence)
    {
        if (sequence.Final != 'm' || sequence.Prefix != '\0' || sequence.Intermediates.Length > 0)
        {
            return;
        }

        style = SgrParser.Apply(style, sequence.Parameters);
    }

    private void Append(string characters)
    {
        if (style != runStyle)
        {
            EndRun();
            runStyle = style;
        }

        text.Append(characters);
    }

    private void EndRun()
    {
        if (text.Length > 0)
        {
            runs.Add(new StyledRun(text.ToString(), runStyle));
            text.Clear();
        }
    }
}
