using System.Buffers;
using System.Text;

namespace Snip.Bat.Paging.Content;

/// <summary>
/// Replaces terminal-active characters with U+FFFD as bat 0.27.0's <c>--sanitize</c> does (<c>sanitize</c> in
/// src/preprocessor.rs): C0 controls but tab, line feed, form feed and a carriage return before a line feed;
/// DEL; the C1 controls; and the bidi and zero-width formatting characters U+061C, U+200B to U+200F, U+202A to
/// U+202E, U+2066 to U+2069 and U+FEFF.
/// </summary>
public static class ContentSanitizer
{
    private const char Replacement = '\uFFFD';

    private static readonly SearchValues<char> Dangerous = SearchValues.Create(
        Span('\u0000', '\u0008') + "\u000B" + Span('\u000D', '\u001F') + Span('\u007F', '\u009F') + "\u061C"
        + Span('\u200B', '\u200F') + Span('\u202A', '\u202E') + Span('\u2066', '\u2069') + "\uFEFF");

    /// <summary>
    /// Sanitizes <paramref name="line"/>.
    /// </summary>
    /// <param name="line">The decoded line, line ending included.</param>
    /// <returns>The line with each dangerous character replaced.</returns>
    public static string Sanitize(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        StringBuilder output = new(line.Length);
        for (int index = 0; index < line.Length; index++)
        {
            char character = line[index];
            bool isLineEnding = character == '\r' && index + 1 < line.Length && line[index + 1] == '\n';
            output.Append(!isLineEnding && IsDangerous(character) ? Replacement : character);
        }

        return output.ToString();
    }

    private static bool IsDangerous(char character)
    {
        return Dangerous.Contains(character);
    }

    private static string Span(char first, char last)
    {
        return new string([.. Enumerable.Range(first, last - first + 1).Select(value => (char)value)]);
    }
}
