using System.Globalization;

namespace Snip.Bat.Themes.Engine;

/// <summary>Writes text in a theme style as bat 0.27.0's <c>as_terminal_escaped</c> does through <c>nu_ansi_term</c>: <c>ESC [</c> codes <c>m</c>, the text, then <c>ESC [0m</c>, or the bare text when the style writes no code.</summary>
public static class TerminalEscapes
{
    /// <summary>Paints text.</summary>
    /// <param name="style">The text's theme style.</param>
    /// <param name="text">The text.</param>
    /// <param name="trueColour">Whether to write 24-bit colour rather than 8-bit.</param>
    /// <param name="coloured">Whether colour is on; when off only the background is written.</param>
    /// <param name="italics">Whether italic is on (<c>--italic-text=always</c>).</param>
    /// <param name="background">The background to write (a highlighted line's), or <see langword="null"/> for none.</param>
    /// <returns>The escaped text; empty text stays empty.</returns>
    public static string Paint(ThemeStyle style, string text, bool trueColour, bool coloured, bool italics, ThemeColour? background)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
        {
            return text;
        }

        List<string> codes = coloured ? AttributeCodes(style.FontStyle, italics) : [];
        AddColour(codes, background, trueColour, 40, "48");
        if (coloured)
        {
            AddColour(codes, style.Foreground, trueColour, 30, "38");
        }

        return codes.Count == 0 ? text : $"\u001b[{string.Join(';', codes)}m{text}\u001b[0m";
    }

    /// <summary>Gets the code that sets a colour, or <see langword="null"/> for the terminal's default colour (alpha 1).</summary>
    /// <param name="colour">The theme colour.</param>
    /// <param name="trueColour">Whether to write 24-bit colour rather than 8-bit.</param>
    /// <param name="namedBase">30 for a foreground, 40 for a background: the base of the eight named colours' codes.</param>
    /// <param name="extended">38 for a foreground, 48 for a background: the extended colour code.</param>
    /// <returns>The code.</returns>
    public static string? ColourCode(ThemeColour colour, bool trueColour, int namedBase, string extended) => colour.Alpha switch
    {
        0 when colour.Red < 8 => (namedBase + colour.Red).ToString(CultureInfo.InvariantCulture),
        0 => Fixed(extended, colour.Red),
        1 => null,
        _ when trueColour => string.Create(CultureInfo.InvariantCulture, $"{extended};2;{colour.Red};{colour.Green};{colour.Blue}"),
        _ => Fixed(extended, Ansi256Approximation.FromRgb(colour.Red, colour.Green, colour.Blue)),
    };

    private static string Fixed(string extended, byte index) => string.Create(CultureInfo.InvariantCulture, $"{extended};5;{index}");

    private static List<string> AttributeCodes(FontStyles fontStyle, bool italics)
    {
        List<string> codes = [];
        AddWhen(codes, fontStyle.HasFlag(FontStyles.Bold), "1");
        AddWhen(codes, italics && fontStyle.HasFlag(FontStyles.Italic), "3");
        AddWhen(codes, fontStyle.HasFlag(FontStyles.Underline), "4");
        return codes;
    }

    private static void AddWhen(List<string> codes, bool condition, string code)
    {
        if (condition)
        {
            codes.Add(code);
        }
    }

    private static void AddColour(List<string> codes, ThemeColour? colour, bool trueColour, int namedBase, string extended)
    {
        if (colour is not null && ColourCode(colour.Value, trueColour, namedBase, extended) is string code)
        {
            codes.Add(code);
        }
    }
}
