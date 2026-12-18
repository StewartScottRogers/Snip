using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Output;

/// <summary>
/// The Select Graphic Rendition sequence that sets a terminal to a <see cref="CellStyle"/> from any
/// style: it always starts with a reset (<c>0</c>), then the attribute codes, then the colours as fzf
/// 0.76.0's light renderer writes them - ANSI 0-7 as 30-37 (40-47), 8-15 as 90-97 (100-107), 16-255
/// as <c>38;5;n</c> (<c>48;5;n</c>) and RGB as <c>38;2;r;g;b</c> (<c>48;2;r;g;b</c>).
/// </summary>
internal static class SgrSequence
{
    private static readonly (CellAttributes Attribute, int Code)[] AttributeCodes =
    [
        (CellAttributes.Bold, 1),
        (CellAttributes.Dim, 2),
        (CellAttributes.Italic, 3),
        (CellAttributes.Underline, 4),
        (CellAttributes.Blink, 5),
        (CellAttributes.Reverse, 7),
        (CellAttributes.Strikethrough, 9),
    ];

    /// <summary>The sequence that sets <paramref name="style"/>; <c>ESC[0m</c> for the default style.</summary>
    /// <param name="style">The style to set.</param>
    /// <returns>The escape sequence.</returns>
    public static string For(CellStyle style)
    {
        StringBuilder sequence = new("\u001b[0");
        foreach ((CellAttributes attribute, int code) in AttributeCodes)
        {
            if (style.Attributes.HasFlag(attribute))
            {
                sequence.Append(';').Append(code);
            }
        }

        AppendColour(sequence, style.Foreground, new ColourCodes(Basic: 30, Bright: 90, Extended: 38));
        AppendColour(sequence, style.Background, new ColourCodes(Basic: 40, Bright: 100, Extended: 48));
        return sequence.Append('m').ToString();
    }

    private static void AppendColour(StringBuilder sequence, TerminalColour colour, ColourCodes codes)
    {
        switch (colour.Kind)
        {
            case TerminalColourKind.Ansi:
                sequence.Append(';').Append(AnsiColourCode(colour.Value, codes));
                break;
            case TerminalColourKind.Rgb:
                sequence.Append(';').Append(codes.Extended).Append(";2;")
                    .Append(colour.Red).Append(';').Append(colour.Green).Append(';').Append(colour.Blue);
                break;
        }
    }

    private static string AnsiColourCode(int index, ColourCodes codes) => index switch
    {
        < 8 => (codes.Basic + index).ToString(CultureInfo.InvariantCulture),
        < 16 => (codes.Bright + index - 8).ToString(CultureInfo.InvariantCulture),
        _ => string.Create(CultureInfo.InvariantCulture, $"{codes.Extended};5;{index}"),
    };

    /// <summary>The first codes of one colour's three forms: 30/40, 90/100 and 38/48.</summary>
    private readonly record struct ColourCodes(int Basic, int Bright, int Extended);
}
