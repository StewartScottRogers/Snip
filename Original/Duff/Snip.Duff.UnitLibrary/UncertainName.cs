using System.Globalization;
using System.Text;

namespace Snip.Duff;

/// <summary>
/// Finds the paths that cannot be trusted to name one file, so that no file is read or printed under another's name (ADR-0447). duff
/// has none: its paths are bytes from the system to its output.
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
    /// <returns>The path as it can be shown and the reason, or <see langword="null"/> when it names one file.</returns>
    public static string? Describe(string path, bool isGiven, bool isWindows)
    {
        string shown = ShowHalfPairs(path, isWindows);
        if (shown.Length != path.Length)
        {
            return $"{shown} is a name that is not valid Unicode";
        }

        return isGiven && path.Contains(Replacement, StringComparison.Ordinal)
            ? $"{path} is a name that may stand for another file's, because it holds U+FFFD"
            : null;
    }

    private static string ShowHalfPairs(string path, bool isWindows)
    {
        StringBuilder shown = new(path.Length);
        for (int index = 0; index < path.Length; index++)
        {
            if (char.IsSurrogatePair(path, index))
            {
                shown.Append(path, index++, 2);
            }
            else
            {
                shown.Append(char.IsSurrogate(path[index]) ? ShowHalfPair(path[index], isWindows) : path[index].ToString());
            }
        }

        return shown.ToString();
    }

    private static string ShowHalfPair(char half, bool isWindows) => !isWindows && half - ByteOutsideUtf8 is >= 0x80 and <= 0xFF
        ? string.Create(CultureInfo.InvariantCulture, $"\\x{half - ByteOutsideUtf8:X2}")
        : string.Create(CultureInfo.InvariantCulture, $"\\u{(int)half:X4}");
}
