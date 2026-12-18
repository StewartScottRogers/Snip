using System.Text;

namespace Snip.Csvkit.Sql.Storage;

/// <summary>
/// SQLite's case rules for names and the NOCASE collation: only the 26 ASCII letters have a case
/// (<c>datatype3.html</c> section 7, "only ASCII characters are case folded"). Every other character is left alone.
/// </summary>
public static class SqlAsciiCase
{
    /// <summary>The text with ASCII <c>a</c> to <c>z</c> made upper case.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The folded text.</returns>
    public static string ToUpper(string text) => Fold(text, 'a', 'z', 'A' - 'a');

    /// <summary>The text with ASCII <c>A</c> to <c>Z</c> made lower case.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The folded text.</returns>
    public static string ToLower(string text) => Fold(text, 'A', 'Z', 'a' - 'A');

    /// <summary>The byte with ASCII <c>A</c> to <c>Z</c> made lower case, as NOCASE compares UTF-8 bytes.</summary>
    /// <param name="value">The byte.</param>
    /// <returns>The folded byte.</returns>
    public static byte ToLower(byte value) => value is >= (byte)'A' and <= (byte)'Z' ? (byte)(value + ('a' - 'A')) : value;

    private static string Fold(string text, char first, char last, int shift)
    {
        ArgumentNullException.ThrowIfNull(text);
        StringBuilder folded = new(text.Length);
        foreach (char character in text)
        {
            folded.Append(character >= first && character <= last ? (char)(character + shift) : character);
        }

        return folded.ToString();
    }
}
