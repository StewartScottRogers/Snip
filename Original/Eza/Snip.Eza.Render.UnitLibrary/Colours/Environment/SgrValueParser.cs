using System.Globalization;
using Snip.Eza.Render.Colours.Theme;

namespace Snip.Eza.Render.Colours.Environment;

/// <summary>Reads the value half of an <c>LS_COLORS</c> or <c>EZA_COLORS</c> entry (<c>1;4;33</c>, <c>38;5;125</c>) into an <see cref="AnsiStyle"/> as eza 0.23.5 does.</summary>
/// <remarks>
/// Measured on the pinned binary. The value is split on <c>;</c> and read left to right. A code that is not a whole number
/// from 0 to 255 written in digits alone (<c>xyz</c>, <c>+31</c>, <c> 31</c>, <c>256</c>, the empty code) is skipped, and leading
/// zeros are allowed (<c>034</c> is 34). 1 to 5 and 7 to 9 switch on an attribute; 30 to 37 and 90 to 97 set the foreground and
/// 40 to 47 and 100 to 107 the background, a later one replacing an earlier; every other number (0, 6, 21, 39, 49 ...) is skipped.
/// 38 and 48 read an extended colour from what follows: exactly <c>5</c> takes the next code as a 256-colour index, exactly
/// <c>2</c> takes the next three as red, green and blue. Those codes are used up even when one is not a number from 0 to 255 or
/// fewer remain, and the colour is then dropped; when what follows 38 is anything else (<c>05</c> included) the 38 is dropped
/// and the next code is read on its own. A value with no usable code is <see cref="AnsiStyle.Plain"/>.
/// </remarks>
public static class SgrValueParser
{
    /// <summary>Reads one entry's value into a style.</summary>
    /// <param name="value">The text after the entry's <c>=</c>.</param>
    /// <returns>The style; <see cref="AnsiStyle.Plain"/> when no code is usable.</returns>
    public static AnsiStyle Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string[] codes = value.Split(';');
        AnsiStyle style = AnsiStyle.Plain;
        int index = 0;
        while (index < codes.Length)
        {
            string code = codes[index++];
            if (TryParseByte(code, out int number))
            {
                style = number is 38 or 48 ? WithExtendedColour(style, number, codes, ref index) : WithCode(style, number);
            }
        }

        return style;
    }

    private static AnsiStyle WithCode(AnsiStyle style, int number)
    {
        string text = number.ToString(CultureInfo.InvariantCulture);
        if (IsColour(number, 30))
        {
            return style with { Foreground = text };
        }

        return IsColour(number, 40)
            ? style with { Background = text }
            : style with { Attributes = style.Attributes | AttributeOf(number) };
    }

    private static AnsiAttributes AttributeOf(int number) => number switch
    {
        1 => AnsiAttributes.Bold,
        2 => AnsiAttributes.Dimmed,
        3 => AnsiAttributes.Italic,
        4 => AnsiAttributes.Underline,
        5 => AnsiAttributes.Blink,
        7 => AnsiAttributes.Reverse,
        8 => AnsiAttributes.Hidden,
        9 => AnsiAttributes.Strikethrough,
        _ => AnsiAttributes.None,
    };

    private static AnsiStyle WithExtendedColour(AnsiStyle style, int number, string[] codes, ref int index)
    {
        string? colour = ReadExtendedColour(codes, ref index);
        if (colour is null)
        {
            return style;
        }

        string parameters = number.ToString(CultureInfo.InvariantCulture) + ";" + colour;
        return number == 38 ? style with { Foreground = parameters } : style with { Background = parameters };
    }

    private static string? ReadExtendedColour(string[] codes, ref int index)
    {
        string form = index < codes.Length ? codes[index] : string.Empty;
        int count = ExtendedColourLength(form);
        if (count == 0)
        {
            return null;
        }

        int start = index + 1;
        index = Math.Min(start + count, codes.Length);
        string[] values = codes[start..index];
        return values.Length == count ? JoinBytes(form, values) : null;
    }

    private static int ExtendedColourLength(string form) => form switch
    {
        "5" => 1,
        "2" => 3,
        _ => 0,
    };

    private static string? JoinBytes(string form, string[] values)
    {
        List<string> parameters = [form];
        foreach (string value in values)
        {
            if (!TryParseByte(value, out int number))
            {
                return null;
            }

            parameters.Add(number.ToString(CultureInfo.InvariantCulture));
        }

        return string.Join(';', parameters);
    }

    private static bool TryParseByte(string code, out int number) =>
        int.TryParse(code, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number <= 255;

    private static bool IsColour(int number, int normalBase) =>
        (number >= normalBase && number <= normalBase + 7) || (number >= normalBase + 60 && number <= normalBase + 67);
}
