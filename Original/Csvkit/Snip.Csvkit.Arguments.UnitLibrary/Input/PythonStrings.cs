using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>Python's <c>str</c> behaviour a csvkit tool's messages depend on, for the tool libraries beside this one.</summary>
public static class PythonStrings
{
    /// <summary><c>repr(text)</c>: the text in quotes, with Python's escapes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Python's representation.</returns>
    public static string Repr(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return PythonText.Repr(text);
    }

    /// <summary>
    /// <c>' '.join(text.split())</c>: the text split at runs of Python whitespace (<c>str.isspace</c>, which
    /// includes U+001C to U+001F), the empty parts dropped, joined by single spaces.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The normalised text.</returns>
    public static string NormalizeSpace(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string spaced = string.Create(text.Length, text, (characters, source) =>
        {
            for (int index = 0; index < source.Length; index++)
            {
                characters[index] = IsSpace(source[index]) ? ' ' : source[index];
            }
        });
        return string.Join(' ', spaced.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Python's <c>str.isspace</c> for one character.</summary>
    /// <param name="character">The character.</param>
    /// <returns>Whether Python counts it as whitespace.</returns>
    public static bool IsSpace(char character) => character is >= '\u001C' and <= '\u001F' || char.IsWhiteSpace(character);
}
