using System.Buffers;

namespace Snip.Bat.Themes.Engine;

/// <summary>A colour in a TextMate theme, read the way syntect reads it: <c>#RGB</c>, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
/// <remarks>An alpha of 0 makes the red component a terminal palette number and an alpha of 1 means the terminal's default colour (bat's <c>ansi</c> and <c>base16</c> themes).</remarks>
/// <param name="Red">The red component.</param>
/// <param name="Green">The green component.</param>
/// <param name="Blue">The blue component.</param>
/// <param name="Alpha">The alpha component; 255 when the text gives none.</param>
public readonly record struct ThemeColour(byte Red, byte Green, byte Blue, byte Alpha)
{
    private static readonly SearchValues<char> HexDigits = SearchValues.Create("0123456789abcdefABCDEF");
    private static readonly int[] ValidDigitCounts = [3, 6, 8];

    /// <summary>Reads a theme colour. As in syntect, each digit of <c>#RGB</c> is the whole component (<c>#abc</c> is 10, 11, 12).</summary>
    /// <param name="text">The colour text.</param>
    /// <param name="colour">The colour read, or the default when the text is not a colour.</param>
    /// <returns>Whether the text is a colour.</returns>
    public static bool TryParse(string text, out ThemeColour colour)
    {
        ArgumentNullException.ThrowIfNull(text);
        colour = default;
        if (!text.StartsWith('#') || text.AsSpan(1).ContainsAnyExcept(HexDigits))
        {
            return false;
        }

        byte[] digits = new byte[text.Length - 1];
        for (int index = 0; index < digits.Length; index++)
        {
            digits[index] = Convert.ToByte(text.Substring(index + 1, 1), 16);
        }

        return TryFromDigits(digits, out colour);
    }

    private static bool TryFromDigits(byte[] digits, out ThemeColour colour)
    {
        colour = default;
        if (!ValidDigitCounts.Contains(digits.Length))
        {
            return false;
        }

        int width = digits.Length / 3;
        byte alpha = digits.Length == 8 ? Component(digits, 3, width) : (byte)255;
        colour = new ThemeColour(Component(digits, 0, width), Component(digits, 1, width), Component(digits, 2, width), alpha);
        return true;
    }

    private static byte Component(byte[] digits, int index, int width) =>
        width == 1 ? digits[index] : (byte)((digits[2 * index] * 16) + digits[(2 * index) + 1]);
}
