using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Parser;

/// <summary>Quotes text as Go's <c>%q</c> verb does, which mlr uses for the token text in a parse error.</summary>
internal static class GoStringQuoting
{
    private static readonly Dictionary<char, string> NamedEscapes = new()
    {
        ['"'] = "\\\"",
        ['\\'] = "\\\\",
        ['\a'] = "\\a",
        ['\b'] = "\\b",
        ['\f'] = "\\f",
        ['\n'] = "\\n",
        ['\r'] = "\\r",
        ['\t'] = "\\t",
        ['\v'] = "\\v",
    };

    /// <summary>Wraps <paramref name="text"/> in double quotes, escaping quotes, backslashes and control characters.</summary>
    /// <param name="text">The text to quote.</param>
    /// <returns>The quoted text.</returns>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(EscapeCharacter(character));
        }

        return quoted.Append('"').ToString();
    }

    private static string EscapeCharacter(char character)
    {
        if (NamedEscapes.TryGetValue(character, out string? escape))
        {
            return escape;
        }

        return char.IsControl(character)
            ? "\\x" + ((int)character).ToString("x2", CultureInfo.InvariantCulture)
            : character.ToString();
    }
}
