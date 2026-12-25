using System.Buffers;
using System.Text;

namespace Snip.Ripgrep.Printer.Colours;

/// <summary>Turns an absolute path into the <c>{path}</c> of a hyperlink, as rg 16.0.0 does.</summary>
public static class HyperlinkPath
{
    private const string VerbatimPrefix = @"\\?\";

    private const string VerbatimUncPrefix = @"UNC\";

    /// <summary>
    /// Encodes an absolute path: ASCII letters, digits, <c>/ : - . _ ~</c> and every other character outside ASCII but a C1 control are kept.
    /// Every other byte is written <c>%XX</c>, one that is not UTF-8 included. On Windows backslashes become slashes, a <c>\\?\</c> prefix is dropped, a drive path gains a
    /// leading slash (<c>/C:/...</c>) and a UNC path starts <c>//server/share</c>.
    /// </summary>
    /// <param name="absolutePath">The absolute path's bytes (UTF-8 on Windows).</param>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The encoded path.</returns>
    public static byte[] Encode(byte[] absolutePath, bool isWindows)
    {
        byte[] path = isWindows ? WindowsForm(absolutePath) : absolutePath;
        List<byte> encoded = new(path.Length);
        for (int start = 0; start < path.Length;)
        {
            int length = KeptLength(path.AsSpan(start));
            if (length > 0)
            {
                encoded.AddRange(path.AsSpan(start, length));
                start += length;
            }
            else
            {
                AppendEncoded(encoded, path[start], isWindows);
                start++;
            }
        }

        return [.. encoded];
    }

    private static byte[] WindowsForm(byte[] absolutePath)
    {
        string path = System.Text.Encoding.UTF8.GetString(absolutePath);
        if (path.StartsWith(VerbatimPrefix, StringComparison.Ordinal))
        {
            path = path[VerbatimPrefix.Length..];
        }

        path = path.StartsWith(VerbatimUncPrefix, StringComparison.Ordinal)
            ? @"\\" + path[VerbatimUncPrefix.Length..]
            : "/" + path;
        return System.Text.Encoding.UTF8.GetBytes(path);
    }

    private static void AppendEncoded(List<byte> encoded, byte value, bool isWindows)
    {
        if (value == (byte)'\\' && isWindows)
        {
            encoded.Add((byte)'/');
        }
        else
        {
            encoded.Add((byte)'%');
            encoded.Add((byte)"0123456789ABCDEF"[value >> 4]);
            encoded.Add((byte)"0123456789ABCDEF"[value & 0xF]);
        }
    }

    // How many bytes the character at the start takes; 0 when it is not kept.
    private static int KeptLength(ReadOnlySpan<byte> path) =>
        Rune.DecodeFromUtf8(path, out Rune character, out int length) == OperationStatus.Done && IsKept(character) ? length : 0;

    private static bool IsKept(Rune character) =>
        character.IsAscii ? char.IsAsciiLetterOrDigit((char)character.Value) || "/:-._~".Contains((char)character.Value, StringComparison.Ordinal) : !Rune.IsControl(character);
}
