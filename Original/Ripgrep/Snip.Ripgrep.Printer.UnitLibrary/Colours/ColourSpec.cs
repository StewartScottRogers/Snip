using System.Text;

namespace Snip.Ripgrep.Printer.Colours;

/// <summary>The colour and style rg 16.0.0 gives one kind of output (path, line number, column, match or highlight).</summary>
/// <param name="Foreground">The foreground colour, or <see langword="null"/> for none.</param>
/// <param name="Background">The background colour, or <see langword="null"/> for none.</param>
/// <param name="Bold">Whether the text is bold.</param>
/// <param name="Intense">Whether named colours are drawn in their intense form.</param>
/// <param name="Underline">Whether the text is underlined.</param>
/// <param name="Italic">Whether the text is italic.</param>
public sealed record ColourSpec(TerminalColour? Foreground, TerminalColour? Background, bool Bold, bool Intense, bool Underline, bool Italic)
{
    /// <summary>The escape sequence that resets every colour and style.</summary>
    public const string ResetSequence = "\e[0m";

    /// <summary>No colour and no style: what <c>type:none</c> sets.</summary>
    public static ColourSpec None { get; } = new(null, null, false, false, false, false);

    /// <summary>Whether this spec sets no colour and no style, so rg leaves matches it would colour uncoloured.</summary>
    public bool IsNone => this == None;

    /// <summary>
    /// The escape sequences rg writes before text in this spec: a reset, then bold, italic, underline,
    /// the foreground and the background, each only when set.
    /// </summary>
    /// <returns>The escape sequences.</returns>
    public string SetSequence()
    {
        StringBuilder sequence = new(ResetSequence);
        AppendWhen(sequence, Bold, "\e[1m");
        AppendWhen(sequence, Italic, "\e[3m");
        AppendWhen(sequence, Underline, "\e[4m");
        sequence.Append(Foreground?.Sequence(foreground: true, Intense));
        sequence.Append(Background?.Sequence(foreground: false, Intense));
        return sequence.ToString();
    }

    private static void AppendWhen(StringBuilder sequence, bool condition, string text)
    {
        if (condition)
        {
            sequence.Append(text);
        }
    }
}
