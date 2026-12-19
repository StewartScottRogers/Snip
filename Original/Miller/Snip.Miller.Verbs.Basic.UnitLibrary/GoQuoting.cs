using System.Globalization;
using System.Text;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Quotes a string as Go's <c>%q</c> verb does, for the messages Miller formats with it.</summary>
internal static class GoQuoting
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

    /// <summary>Quotes <paramref name="text"/>: double quotes around it, <c>\"</c> and <c>\\</c> escaped, control characters as <c>\t</c>, <c>\x01</c> or <c>\u0085</c>.</summary>
    public static string Quote(string text)
    {
        StringBuilder quoted = new("\"");
        foreach (char character in text)
        {
            quoted.Append(Escape(character));
        }

        return quoted.Append('"').ToString();
    }

    private static string Escape(char character)
    {
        if (NamedEscapes.TryGetValue(character, out string? named))
        {
            return named;
        }

        return char.IsControl(character) ? EscapeControl(character) : character.ToString();
    }

    private static string EscapeControl(char character) =>
        character < 0x80 ? "\\x" + ((int)character).ToString("x2", CultureInfo.InvariantCulture) : "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture);
}
