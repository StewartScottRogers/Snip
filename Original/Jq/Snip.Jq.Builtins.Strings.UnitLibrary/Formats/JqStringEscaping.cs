using System.Text;

namespace Snip.Jq.Builtins.Strings.Formats;

/// <summary>
/// builtin.c's <c>escape_string</c>: a string with each listed character replaced by its escape, and NUL always
/// written as the two characters <c>\0</c>.
/// </summary>
internal static class JqStringEscaping
{
    /// <summary>Escapes a string.</summary>
    /// <param name="text">The string.</param>
    /// <param name="escapes">The replacement for each character that has one.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The escaped string.</returns>
    public static string Escape(string text, IReadOnlyDictionary<char, string> escapes, CancellationToken cancellation)
    {
        StringBuilder escaped = new(text.Length);
        foreach (char character in text)
        {
            cancellation.ThrowIfCancellationRequested();
            escaped.Append(character == '\0' ? "\\0" : escapes.GetValueOrDefault(character) ?? character.ToString());
        }

        return escaped.ToString();
    }
}
