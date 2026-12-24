using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Ansi;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.List;

/// <summary>
/// Reads one result's text with its colour codes as fzf 0.76.0 does under <c>--ansi</c> (<c>extractColor</c> in
/// <c>src/ansi.go</c> and the marker <c>src/core.go</c> adds, MIT): escape sequences are taken out, colours become spans,
/// and <c>ESC[K</c> under a background fills the line it is on. As in fzf, a line feed is never coloured, and the text
/// after the last code that changed something keeps its colour only when no code follows it.
/// </summary>
internal sealed class FzfAnsiTextReader
{
    private readonly StringBuilder text = new();
    private readonly List<FzfColourSpan> colours = [];
    private readonly Dictionary<int, TerminalColour> lineFills = [];
    private FzfAnsiState state;
    private int runeCount;
    private int spanStart;

    private FzfAnsiTextReader(FzfAnsiState atStart) => state = atStart;

    /// <summary>The result <paramref name="coloredText"/> makes.</summary>
    /// <param name="coloredText">The text with its escape sequences.</param>
    /// <param name="atStart">The colours and attributes set where the text begins.</param>
    /// <returns>The result.</returns>
    public static FzfListItem Read(string coloredText, FzfAnsiState atStart)
    {
        FzfAnsiTextReader reader = new(atStart);
        int position = 0;
        foreach (Match sequence in FzfAnsiEscapes.In(coloredText))
        {
            reader.ReadText(coloredText.AsSpan(position, sequence.Index - position));
            reader.ReadSequence(sequence.Value);
            position = sequence.Index + sequence.Length;
        }

        reader.ReadLastText(coloredText.AsSpan(position));
        return new FzfListItem(reader.text.ToString()) { Colours = reader.colours, LineFills = reader.lineFills };
    }

    private void ReadText(ReadOnlySpan<char> characters)
    {
        int lineFeed = characters.IndexOf('\n');
        while (lineFeed >= 0)
        {
            Append(characters[..lineFeed]);
            ReadLineFeed();
            characters = characters[(lineFeed + 1)..];
            lineFeed = characters.IndexOf('\n');
        }

        Append(characters);
    }

    private void ReadLineFeed()
    {
        EndSpan();
        Append("\n");
        FillLineEndingAt(runeCount);
        state = state with { LineBackground = FzfAnsiState.Unset };
        spanStart = runeCount;
    }

    private void ReadSequence(string sequence)
    {
        FzfAnsiState next = state.After(sequence);
        if (next == state)
        {
            return;
        }

        EndSpan();
        state = next;
        spanStart = runeCount;
    }

    /// <summary>The text after the last sequence: when there is none, the last span stays empty and the fill lies where it started.</summary>
    private void ReadLastText(ReadOnlySpan<char> characters)
    {
        ReadText(characters);
        bool endsInText = characters.Length > 0 && characters[^1] != '\n';
        if (endsInText)
        {
            EndSpan();
        }

        FillLineEndingAt(endsInText ? runeCount : spanStart);
    }

    private void Append(ReadOnlySpan<char> characters)
    {
        text.Append(characters);
        foreach (Rune _ in characters.EnumerateRunes())
        {
            runeCount++;
        }
    }

    private void EndSpan()
    {
        if (state != FzfAnsiState.None && runeCount > spanStart)
        {
            colours.Add(new FzfColourSpan(new FzfRuneRange(spanStart, runeCount), state.Over(CellStyle.Default, true)));
        }
    }

    private void FillLineEndingAt(int position)
    {
        if (state.LineBackground != FzfAnsiState.Unset)
        {
            lineFills[position] = FzfAnsiState.ColourOr(state.LineBackground, TerminalColour.Default);
        }
    }
}
