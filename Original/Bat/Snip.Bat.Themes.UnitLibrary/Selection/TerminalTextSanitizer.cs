using System.Globalization;
using System.Text;

namespace Snip.Bat.Themes.Selection;

/// <summary>Makes text safe to print to a terminal, bat 0.27.0's <c>sanitize_for_terminal</c>: a C0 control but tab becomes caret notation, DEL <c>^?</c> and a C1 control <c>\u{hex}</c>.</summary>
internal static class TerminalTextSanitizer
{
    /// <summary>Sanitizes text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with its control characters made visible.</returns>
    public static string Sanitize(string text)
    {
        StringBuilder sanitized = new(text.Length + 8);
        foreach (char character in text)
        {
            sanitized.Append(Visible(character));
        }

        return sanitized.ToString();
    }

    private static string Visible(char character) => character switch
    {
        '\t' => "\t",
        < '\u0020' => "^" + (char)(0x40 + character),
        '\u007f' => "^?",
        >= '\u0080' and <= '\u009f' => "\\u{" + ((int)character).ToString("x", CultureInfo.InvariantCulture) + "}",
        _ => character.ToString(),
    };
}
