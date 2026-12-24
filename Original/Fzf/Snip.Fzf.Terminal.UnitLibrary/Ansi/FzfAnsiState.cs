using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Ansi;

/// <summary>
/// The colours and attributes in effect in text with colour codes, fzf 0.76.0's <c>ansiState</c> (<c>src/ansi.go</c>, MIT).
/// A colour is fzf's own number for it: <see cref="Unset"/>, a palette index, or an RGB value with <see cref="RgbFlag"/>; an
/// index past the palette shows the terminal's default colour. Links and underline colours and styles are read past, since a
/// cell does not hold them. Start from <see cref="None"/>: in <see langword="default"/> both colours are black.
/// </summary>
/// <param name="Foreground">The text colour.</param>
/// <param name="Background">The background colour.</param>
/// <param name="Attributes">The attributes.</param>
/// <param name="LineBackground">The background the rest of the line is filled with after <c>ESC[K</c>, or <see cref="Unset"/>.</param>
public readonly record struct FzfAnsiState(long Foreground, long Background, CellAttributes Attributes, long LineBackground)
{
    /// <summary>The number of a colour that is not set.</summary>
    public const long Unset = -1;

    /// <summary>The bit that marks a colour's number as RGB.</summary>
    public const long RgbFlag = 1 << 24;

    private static readonly (CellAttributes Attribute, char Code)[] AttributeCodes =
    [
        (CellAttributes.Bold, '1'),
        (CellAttributes.Dim, '2'),
        (CellAttributes.Italic, '3'),
        (CellAttributes.Underline, '4'),
        (CellAttributes.Blink, '5'),
        (CellAttributes.Reverse, '7'),
        (CellAttributes.Strikethrough, '9'),
    ];

    /// <summary>Gets the state no escape sequence has changed.</summary>
    public static FzfAnsiState None { get; } = new(Unset, Unset, CellAttributes.None, Unset);

    /// <summary>The colour of fzf's number <paramref name="colour"/>, or <paramref name="unset"/> when it is not set.</summary>
    /// <param name="colour">fzf's number.</param>
    /// <param name="unset">The colour to give when it is not set.</param>
    /// <returns>The colour.</returns>
    public static TerminalColour ColourOr(long colour, TerminalColour unset)
    {
        if (colour == Unset)
        {
            return unset;
        }

        if ((colour & RgbFlag) != 0)
        {
            return TerminalColour.FromRgb((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour);
        }

        return colour <= byte.MaxValue ? TerminalColour.FromAnsi((byte)colour) : TerminalColour.Default;
    }

    /// <summary>fzf's <c>interpretCode</c>: the state after one escape sequence; one that is neither SGR nor <c>ESC[K</c> changes nothing.</summary>
    /// <param name="sequence">The sequence, as <see cref="FzfAnsiEscapes"/> finds it.</param>
    /// <returns>The state after it.</returns>
    public FzfAnsiState After(string sequence)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        if (sequence.StartsWith("\u001b[", StringComparison.Ordinal) && sequence.EndsWith('m'))
        {
            return new FzfAnsiSgr(this).Apply(sequence[2..^1]);
        }

        bool erasesLine = sequence.EndsWith("0K", StringComparison.Ordinal) || sequence.EndsWith("[K", StringComparison.Ordinal);
        return erasesLine ? this with { LineBackground = Background } : this;
    }

    /// <summary>
    /// The state <paramref name="line"/> leaves open for the text after it (fzf's <c>lineAnsiState</c>): its complete escape
    /// sequences applied in order, without the background <c>ESC[K</c> fills a line with, which ends with the line.
    /// </summary>
    /// <param name="line">A line, or a field of one, with its escape sequences.</param>
    /// <returns>The state after it.</returns>
    public FzfAnsiState AfterLine(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        FzfAnsiState state = this;
        if (line.Contains('\u001b', StringComparison.Ordinal))
        {
            foreach (Match sequence in FzfAnsiEscapes.In(line))
            {
                state = state.After(sequence.Value);
            }
        }

        return state with { LineBackground = Unset };
    }

    /// <summary>
    /// The one SGR sequence that sets this state's colours and attributes after a reset, or nothing when none is set (fzf's
    /// <c>ToString</c>). It is written from the parsed state alone, so it holds nothing else of the text it was read from.
    /// </summary>
    /// <returns>The sequence.</returns>
    public string ToSequence()
    {
        StringBuilder codes = new();
        foreach ((CellAttributes attribute, char code) in AttributeCodes)
        {
            if (Attributes.HasFlag(attribute))
            {
                codes.Append(code).Append(';');
            }
        }

        AppendColour(codes, Foreground, "38");
        AppendColour(codes, Background, "48");
        return codes.Length == 0 ? string.Empty : $"\u001b[{codes.ToString(0, codes.Length - 1)}m";
    }

    /// <summary>The style text is drawn in: this state's colours where set (when colours are shown), otherwise <paramref name="plain"/>'s, with its attributes.</summary>
    /// <param name="plain">The colours of text without colour codes.</param>
    /// <param name="colored">Whether colours are shown.</param>
    /// <returns>The style.</returns>
    public CellStyle Over(CellStyle plain, bool colored) => colored
        ? new CellStyle(ColourOr(Foreground, plain.Foreground), ColourOr(Background, plain.Background), Attributes)
        : plain with { Attributes = Attributes };

    // An index past the palette has no code: fzf writes none for it either.
    private static void AppendColour(StringBuilder codes, long colour, string extended)
    {
        if (colour >= RgbFlag)
        {
            codes.Append(CultureInfo.InvariantCulture, $"{extended};2;{(byte)(colour >> 16)};{(byte)(colour >> 8)};{(byte)colour};");
        }
        else if (colour is >= 0 and <= byte.MaxValue)
        {
            codes.Append(CultureInfo.InvariantCulture, $"{extended};5;{colour};");
        }
    }
}
