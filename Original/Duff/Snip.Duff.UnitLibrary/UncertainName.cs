using System.Globalization;
using System.Text;

namespace Snip.Duff;

/// <summary>
/// Finds the paths that cannot be trusted to name one file, or cannot be written without becoming another's name, so that no file is
/// read or printed under another's name (ADR-0447, ADR-0467). duff has none: its paths are bytes from the system to its output.
/// </summary>
internal static class UncertainName
{
    // Snip.UnixPaths holds a byte that is not UTF-8 as this plus the byte.
    private const int ByteOutsideUtf8 = 0xDC00;

    // What stands in a text for whatever could not be read as Unicode, and so in the texts of any number of names.
    private const char Replacement = '\uFFFD';

    /// <summary>Tells why a path is left out, as the end of a warning, or that it is not.</summary>
    /// <param name="path">The path.</param>
    /// <param name="isGiven">Whether it came as text, as an argument or on standard input, rather than from a directory.</param>
    /// <param name="isWindows">Whether names are UTF-16, rather than bytes held by <c>Snip.UnixPaths</c>.</param>
    /// <param name="writesBytes">Whether standard output takes the bytes of a name that is not UTF-8; a writer of text gets U+FFFD for them.</param>
    /// <returns>The path as it can be shown and the reason, or <see langword="null"/> when it names one file.</returns>
    public static string? Describe(string path, bool isGiven, bool isWindows, bool writesBytes)
    {
        string shown = ShowHalfPairs(path, isWindows, writesBytes);
        if (shown != path)
        {
            return $"{shown} is a name that is not valid Unicode";
        }

        return isGiven && path.Contains(Replacement, StringComparison.Ordinal)
            ? $"{path} is a name that may stand for another file's, because it holds U+FFFD"
            : null;
    }

    // The path itself when every half pair in it is a byte that can be written; else all of them as text.
    private static string ShowHalfPairs(string path, bool isWindows, bool writesBytes)
    {
        StringBuilder shown = new(path.Length);
        bool canBeWritten = true;
        for (int index = 0; index < path.Length; index++)
        {
            if (char.IsSurrogatePair(path, index))
            {
                shown.Append(path, index++, 2);
            }
            else if (char.IsSurrogate(path[index]))
            {
                canBeWritten &= writesBytes && IsByte(path[index], isWindows);
                shown.Append(ShowHalfPair(path[index], isWindows));
            }
            else
            {
                shown.Append(path[index]);
            }
        }

        return canBeWritten ? path : shown.ToString();
    }

    private static bool IsByte(char half, bool isWindows) => !isWindows && half - ByteOutsideUtf8 is >= 0x80 and <= 0xFF;

    private static string ShowHalfPair(char half, bool isWindows) => IsByte(half, isWindows)
        ? string.Create(CultureInfo.InvariantCulture, $"\\x{half - ByteOutsideUtf8:X2}")
        : string.Create(CultureInfo.InvariantCulture, $"\\u{(int)half:X4}");
}
