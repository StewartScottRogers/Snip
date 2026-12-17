using System.Globalization;

namespace Snip.Duff.Verification;

/// <summary>
/// duff's cluster header: the default <c>-f</c> formats, whether a format needs the digest,
/// and the expansion of a format's escapes. Altered C# port of duff 0.5.2
/// (<c>src/duff.c</c> lines 277-282, <c>src/duffutil.c</c> <c>cluster_header_uses_digest</c>
/// and <c>print_cluster_header</c>).
/// </summary>
public static class ClusterHeader
{
    /// <summary>The default header without <c>-t</c> (duff.c line 282).</summary>
    public const string DefaultDigestFormat = "%n files in cluster %i (%s bytes, digest %d)";

    /// <summary>The default header with <c>-t</c> (duff.c line 280).</summary>
    public const string DefaultThoroughFormat = "%n files in cluster %i (%s bytes)";

    /// <summary>Returns duff's default header format for thorough mode or digest mode.</summary>
    /// <param name="thorough">Whether <c>-t</c> was given.</param>
    /// <returns>The format duff uses when no <c>-f</c> is given.</returns>
    public static string DefaultFormat(bool thorough) => thorough ? DefaultThoroughFormat : DefaultDigestFormat;

    /// <summary>
    /// Returns whether <paramref name="format"/> uses <c>%c</c> or <c>%d</c>, scanning as
    /// duff's <c>cluster_header_uses_digest</c> does: the character after each <c>%</c> is
    /// consumed, so <c>%%d</c> does not use the digest.
    /// </summary>
    /// <param name="format">The header format.</param>
    /// <returns><see langword="true"/> when the header prints the digest.</returns>
    public static bool UsesDigest(string format)
    {
        ArgumentNullException.ThrowIfNull(format);
        int percent = format.IndexOf('%');
        while (percent >= 0 && percent + 1 < format.Length)
        {
            if (IsDigestEscape(format[percent + 1]))
            {
                return true;
            }

            percent = format.IndexOf('%', percent + 2);
        }

        return false;
    }

    private static bool IsDigestEscape(char escape) => escape == 'c' || escape == 'd';

    /// <summary>
    /// Writes the header for one cluster, expanding <c>%n</c>, <c>%i</c>, <c>%s</c>,
    /// <c>%c</c>, <c>%d</c> and <c>%%</c>. A <c>%</c> before any other printable or space
    /// character prints as written; before any other character it prints nothing; a
    /// trailing <c>%</c> prints a newline and ends the header. No terminator is written.
    /// </summary>
    /// <param name="output">Where the header is written.</param>
    /// <param name="format">The header format.</param>
    /// <param name="count">The number of files in the cluster.</param>
    /// <param name="index">The cluster's index, from 1.</param>
    /// <param name="size">The size of each file in bytes.</param>
    /// <param name="digest">The first file's digest, printed as lower-case hex.</param>
    public static void Write(TextWriter output, string format, int count, int index, long size, ReadOnlySpan<byte> digest)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(format);
        for (int position = 0; position < format.Length; position++)
        {
            if (format[position] != '%')
            {
                output.Write(format[position]);
                continue;
            }

            position++;
            if (position == format.Length)
            {
                output.Write('\n');
                return;
            }

            WriteEscape(output, format[position], count, index, size, digest);
        }
    }

    private static void WriteEscape(TextWriter output, char escape, int count, int index, long size, ReadOnlySpan<byte> digest)
    {
        if (IsDigestEscape(escape))
        {
            output.Write(Convert.ToHexStringLower(digest));
            return;
        }

        output.Write(NumberEscape(escape, count, index, size) ?? OtherEscape(escape));
    }

    private static string? NumberEscape(char escape, int count, int index, long size)
    {
        long? value = escape switch
        {
            's' => size,
            'i' => index,
            'n' => count,
            _ => null,
        };
        return value?.ToString(CultureInfo.InvariantCulture);
    }

    // '%' prints one percent sign; any other character that is isgraph or isspace prints
    // after a '%' as written; anything else prints nothing.
    private static string OtherEscape(char escape)
    {
        if (escape == '%')
        {
            return "%";
        }

        return IsGraphOrSpace(escape) ? string.Concat("%", escape.ToString()) : string.Empty;
    }

    // C's isgraph or isspace in the C locale: ' ' to '~', or one of '\t', '\n', '\v', '\f', '\r'.
    private static bool IsGraphOrSpace(char character) =>
        (uint)(character - ' ') <= '~' - ' ' || (uint)(character - '\t') <= '\r' - '\t';
}
