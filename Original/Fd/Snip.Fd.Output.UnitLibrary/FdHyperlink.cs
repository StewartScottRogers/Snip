using System.Globalization;
using System.Text;
using Snip.UnixPaths;

namespace Snip.Fd.Output;

/// <summary>
/// The <c>file://</c> address fd 10.5.2's <c>--hyperlink</c> links a result to: the host, then the result's full path with every byte
/// percent-encoded but ASCII letters, digits and <c>/ : - . _ ~</c>, so that no name can end the escape sequence that holds it.
/// </summary>
/// <param name="currentDirectory">The full path of the directory a relative path starts from.</param>
/// <param name="host">The host's name, written as it is; on Windows fd writes <c>/</c>.</param>
/// <param name="isWindows">Whether to write paths as fd for Windows does, where <c>\</c> is written as <c>/</c>.</param>
public sealed class FdHyperlink(string currentDirectory, string host, bool isWindows)
{
    private const string Unencoded = "/:-._~";

    /// <summary>Gives a result's address.</summary>
    /// <param name="path">The result's path, before any <c>./</c> is taken off it.</param>
    /// <returns>The address, ASCII but for what the host name holds.</returns>
    public string UrlFor(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        StringBuilder url = new("file://");
        _ = url.Append(host);
        string full = FullPath(path);
        foreach (byte one in isWindows ? (IEnumerable<byte>)WindowsBytes(full) : PathBytes.Of(full))
        {
            Encode(url, one);
        }

        return url.ToString();
    }

    private void Encode(StringBuilder url, byte one)
    {
        char character = (char)one;
        if (char.IsAsciiLetterOrDigit(character) || Unencoded.Contains(character, StringComparison.Ordinal))
        {
            _ = url.Append(character);
        }
        else if (isWindows && character == '\\')
        {
            _ = url.Append('/');
        }
        else
        {
            _ = url.Append(CultureInfo.InvariantCulture, $"%{one:X2}");
        }
    }

    private bool IsSeparator(char character) => character == '/' || (isWindows && character == '\\');

    // As Rust joins a path to the current directory: not normalised, but for the leading . it takes off first.
    private string FullPath(string path)
    {
        if (isWindows)
        {
            return WindowsFullPath(path);
        }

        return path.StartsWith('/') ? path : Join(WithoutLeadingDot(path), '/');
    }

    // A path that names a drive is left as it is; one that starts at the current drive's root is put on that drive.
    private string WindowsFullPath(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return WithoutVerbatimPrefix(path);
        }

        if (NamesDrive(path))
        {
            return path;
        }

        return HasSeparatorAt(path, 0) ? OnCurrentDrive(path) : Join(WithoutLeadingDot(path), '\\');
    }

    private string OnCurrentDrive(string path) => HasSeparatorAt(path, 1) ? path : currentDirectory[..2] + path;

    private bool HasSeparatorAt(string path, int index) => index < path.Length && IsSeparator(path[index]);

    private static bool NamesDrive(string path) => path.IndexOf(':', StringComparison.Ordinal) == 1;

    private static string WithoutVerbatimPrefix(string path)
    {
        string rest = path[4..];
        if (NamesDrive(rest))
        {
            return rest;
        }

        return rest.StartsWith(@"UNC\", StringComparison.Ordinal) ? @"\\" + rest[4..] : path;
    }

    private string WithoutLeadingDot(string path)
    {
        bool startsWithDot = path.StartsWith('.') && (path.Length == 1 || IsSeparator(path[1]));
        char[] separators = isWindows ? ['\\', '/'] : ['/'];
        return startsWithDot ? path[1..].TrimStart(separators) : path;
    }

    private string Join(string path, char separator) =>
        IsSeparator(currentDirectory[^1]) ? currentDirectory + path : currentDirectory + separator + path;

    // Windows names are UTF-16 that may hold half a surrogate pair, which Rust writes as the three bytes its number would have.
    private static List<byte> WindowsBytes(string text)
    {
        List<byte> bytes = new(text.Length);
        Span<byte> encoded = stackalloc byte[4];
        for (int index = 0; index < text.Length;)
        {
            if (Rune.TryGetRuneAt(text, index, out Rune rune))
            {
                bytes.AddRange(encoded[..rune.EncodeToUtf8(encoded)]);
                index += rune.Utf16SequenceLength;
            }
            else
            {
                int half = text[index++];
                bytes.AddRange([(byte)(0xE0 | (half >> 12)), (byte)(0x80 | ((half >> 6) & 0x3F)), (byte)(0x80 | (half & 0x3F))]);
            }
        }

        return bytes;
    }
}
