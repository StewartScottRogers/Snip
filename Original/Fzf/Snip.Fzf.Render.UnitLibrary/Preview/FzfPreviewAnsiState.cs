using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Preview;

/// <summary>
/// The colours and attributes in effect in preview text, fzf 0.76.0's <c>ansiState</c>. A colour is fzf's own number for it:
/// <see cref="Unset"/>, a palette index, or an RGB value with <see cref="RgbFlag"/>; an index past the palette shows the
/// terminal's default colour. Links and underline colours and styles are read past, since a cell does not hold them.
/// </summary>
/// <param name="Foreground">The text colour.</param>
/// <param name="Background">The background colour.</param>
/// <param name="Attributes">The attributes.</param>
/// <param name="LineBackground">The background the rest of the line is filled with after <c>ESC[K</c>, or <see cref="Unset"/>.</param>
internal readonly record struct FzfPreviewAnsiState(long Foreground, long Background, CellAttributes Attributes, long LineBackground)
{
    /// <summary>The number of a colour that is not set.</summary>
    public const long Unset = -1;

    /// <summary>The bit that marks a colour's number as RGB.</summary>
    public const long RgbFlag = 1 << 24;

    /// <summary>The state no escape sequence has changed.</summary>
    public static FzfPreviewAnsiState None { get; } = new(Unset, Unset, CellAttributes.None, Unset);

    /// <summary>fzf's <c>interpretCode</c>: the state after one escape sequence; one that is neither SGR nor <c>ESC[K</c> changes nothing.</summary>
    /// <param name="sequence">The sequence, as <see cref="FzfPreviewEscapes"/> finds it.</param>
    public FzfPreviewAnsiState After(string sequence)
    {
        if (sequence.StartsWith("\u001b[", StringComparison.Ordinal) && sequence.EndsWith('m'))
        {
            return new FzfPreviewSgr(this).Apply(sequence[2..^1]);
        }

        bool erasesLine = sequence.EndsWith("0K", StringComparison.Ordinal) || sequence.EndsWith("[K", StringComparison.Ordinal);
        return erasesLine ? this with { LineBackground = Background } : this;
    }

    /// <summary>The style text is drawn in: this state's colours where set (when colours are shown), otherwise <paramref name="plain"/>'s, with its attributes.</summary>
    /// <param name="plain">The preview's own colours.</param>
    /// <param name="colored">Whether colours are shown.</param>
    public CellStyle Over(CellStyle plain, bool colored) => colored
        ? new CellStyle(ColourOr(Foreground, plain.Foreground), ColourOr(Background, plain.Background), Attributes)
        : plain with { Attributes = Attributes };

    /// <summary>The colour of fzf's number <paramref name="colour"/>, or <paramref name="unset"/> when it is not set.</summary>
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
}
