namespace Snip.Ripgrep.Printer.Colours;

/// <summary>Turns an absolute path into the <c>{path}</c> of a hyperlink, as rg 16.0.0 does.</summary>
public static class HyperlinkPath
{
    private const string VerbatimPrefix = @"\\?\";

    private const string VerbatimUncPrefix = @"UNC\";

    /// <summary>
    /// Encodes an absolute path: ASCII letters, digits, <c>/ : - . _ ~</c> and every non-ASCII byte are kept, every other byte
    /// is written <c>%XX</c>. On Windows backslashes become slashes, a <c>\\?\</c> prefix is dropped, a drive path gains a
    /// leading slash (<c>/C:/...</c>) and a UNC path starts <c>//server/share</c>.
    /// </summary>
    /// <param name="absolutePath">The absolute path's bytes (UTF-8 on Windows).</param>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The encoded path.</returns>
    public static byte[] Encode(byte[] absolutePath, bool isWindows)
    {
        byte[] path = isWindows ? WindowsForm(absolutePath) : absolutePath;
        List<byte> encoded = new(path.Length);
        foreach (byte value in path)
        {
            AppendEncoded(encoded, value, isWindows);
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
        else if (IsKept(value))
        {
            encoded.Add(value);
        }
        else
        {
            encoded.Add((byte)'%');
            encoded.Add((byte)"0123456789ABCDEF"[value >> 4]);
            encoded.Add((byte)"0123456789ABCDEF"[value & 0xF]);
        }
    }

    private static bool IsKept(byte value) =>
        value >= 0x80 || char.IsAsciiLetterOrDigit((char)value) || "/:-._~".Contains((char)value, StringComparison.Ordinal);
}
