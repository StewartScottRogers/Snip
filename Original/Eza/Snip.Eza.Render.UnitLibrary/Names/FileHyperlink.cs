using System.Globalization;
using System.Text;

namespace Snip.Eza.Render.Names;

/// <summary>Wraps a name in the OSC 8 terminal hyperlink <c>--hyperlink</c> prints.</summary>
/// <remarks>
/// Measured on eza 0.23.5: <c>ESC ] 8 ; ; file://PATH ESC \</c>, the name, then <c>ESC ] 8 ; ; ESC \</c>. PATH is the entry's
/// path with symbolic links resolved and Windows' <c>\\?\</c> prefix dropped (<c>file://C:\Users\a%20b\x.txt</c>), its
/// separators kept; a space and every byte of a non-ASCII character's UTF-8 are percent-encoded (<c>é</c> is <c>%C3%A9</c>),
/// and nothing else is (<c>#</c>, <c>%</c>, <c>!$&amp;()+,;=@[^`{~</c> stay as they are).
/// </remarks>
public static class FileHyperlink
{
    /// <summary>The sequence that closes a hyperlink.</summary>
    public const string Close = "\u001b]8;;\u001b\\";

    private const string VerbatimPrefix = @"\\?\";

    /// <summary>Returns the sequence that opens a hyperlink to a path.</summary>
    /// <param name="resolvedPath">The entry's absolute path with symbolic links resolved.</param>
    /// <returns>The opening sequence.</returns>
    public static string Open(string resolvedPath)
    {
        ArgumentNullException.ThrowIfNull(resolvedPath);
        string path = resolvedPath.StartsWith(VerbatimPrefix, StringComparison.Ordinal) ? resolvedPath[VerbatimPrefix.Length..] : resolvedPath;
        return "\u001b]8;;file://" + Encode(path) + "\u001b\\";
    }

    private static string Encode(string path)
    {
        StringBuilder encoded = new(path.Length);
        foreach (byte b in Encoding.UTF8.GetBytes(path))
        {
            if (b <= 0x20 || b >= 0x7F)
            {
                encoded.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
            }
            else
            {
                encoded.Append((char)b);
            }
        }

        return encoded.ToString();
    }
}
