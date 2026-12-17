using System.Globalization;

namespace Snip.Ripgrep.Printer.Colours;

/// <summary>A colour in a <c>--colors</c> spec: a name, an ANSI 256-colour number or an RGB triple, as rg 16.0.0 reads it.</summary>
/// <param name="Kind">How the colour is given.</param>
/// <param name="Code">The named colour's ANSI index (black 0 to white 7), the 256-colour number, or the red component.</param>
/// <param name="Green">The green component of an RGB colour.</param>
/// <param name="Blue">The blue component of an RGB colour.</param>
public readonly record struct TerminalColour(TerminalColourKind Kind, byte Code, byte Green = 0, byte Blue = 0)
{
    private static readonly string[] NamesInMessageOrder = ["black", "blue", "green", "red", "cyan", "magenta", "yellow", "white"];

    private static readonly byte[] AnsiIndexInMessageOrder = [0, 4, 2, 1, 6, 5, 3, 7];

    /// <summary>Reads a colour the way rg does: a name in any case, a number 0-255 (or <c>0x</c> hex), or three such numbers separated by commas.</summary>
    /// <param name="text">The colour as written after <c>fg:</c> or <c>bg:</c>.</param>
    /// <returns>The colour.</returns>
    /// <exception cref="ColourSpecFormatException">The text is not a colour rg accepts; the message is rg's.</exception>
    public static TerminalColour Parse(string text)
    {
        int named = Array.IndexOf(NamesInMessageOrder, text.ToLowerInvariant());
        if (named >= 0)
        {
            return new TerminalColour(TerminalColourKind.Named, AnsiIndexInMessageOrder[named]);
        }

        string[] codes = text.Split(',');
        return codes.Length == 1 ? ParseAnsi256(text) : ParseRgb(text, codes);
    }

    /// <summary>The escape sequence that sets this colour as the foreground or background, with rg's intense form for named colours.</summary>
    /// <param name="foreground"><see langword="true"/> for the foreground, <see langword="false"/> for the background.</param>
    /// <param name="intense">Whether the <c>intense</c> style is on, which brightens a named colour.</param>
    /// <returns>The escape sequence.</returns>
    public string Sequence(bool foreground, bool intense) => Kind switch
    {
        TerminalColourKind.Named when intense => Extended(foreground, $"5;{Code + 8}"),
        TerminalColourKind.Named => $"\e[{(foreground ? 3 : 4)}{Code}m",
        TerminalColourKind.Ansi256 => Extended(foreground, $"5;{Code}"),
        _ => Extended(foreground, $"2;{Code};{Green};{Blue}"),
    };

    private static string Extended(bool foreground, string rest) => $"\e[{(foreground ? 38 : 48)};{rest}m";

    private static TerminalColour ParseAnsi256(string text)
    {
        if (TryParseNumber(text, out byte number))
        {
            return new TerminalColour(TerminalColourKind.Ansi256, number);
        }

        if (text.All(char.IsAsciiHexDigit))
        {
            throw new ColourSpecFormatException($"unrecognized ansi256 color number, should be '[0-255]' (or a hex number), but is '{text}'");
        }

        throw new ColourSpecFormatException($"unrecognized color name '{text}'. Choose from: {string.Join(", ", NamesInMessageOrder)}");
    }

    private static TerminalColour ParseRgb(string text, string[] codes)
    {
        byte[] components = new byte[3];
        bool valid = codes.Length == 3
            && TryParseNumber(codes[0], out components[0])
            && TryParseNumber(codes[1], out components[1])
            && TryParseNumber(codes[2], out components[2]);
        return valid
            ? new TerminalColour(TerminalColourKind.Rgb, components[0], components[1], components[2])
            : throw new ColourSpecFormatException($"unrecognized RGB color triple, should be '[0-255],[0-255],[0-255]' (or a hex triple), but is '{text}'");
    }

    private static bool TryParseNumber(string text, out byte number)
    {
        bool hex = text.StartsWith("0x", StringComparison.Ordinal);
        string digits = hex ? text[2..] : text;
        if (digits.Length > 1 && digits[0] == '+')
        {
            digits = digits[1..];
        }

        NumberStyles style = hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None;
        return byte.TryParse(digits, style, CultureInfo.InvariantCulture, out number);
    }
}
