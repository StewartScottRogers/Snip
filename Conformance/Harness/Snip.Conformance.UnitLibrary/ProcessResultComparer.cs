using System.Globalization;
using System.Text;

namespace Snip.Conformance;

/// <summary>Compares two program runs byte for byte and describes every difference for a reader.</summary>
public static class ProcessResultComparer
{
    /// <summary>The most differing lines shown from each side of a stream.</summary>
    public const int ShownLineLimit = 20;

    /// <summary>Describes how Snip's exit code, standard output and standard error differ from the upstream's.</summary>
    /// <param name="upstream">The expected result.</param>
    /// <param name="snip">The actual result.</param>
    /// <returns>
    /// Empty when all three are identical. Otherwise one part per difference; a stream's part gives the first
    /// differing byte, then the lines that differ, <c>-</c> for the upstream's and <c>+</c> for Snip's, with
    /// every byte that is not printable ASCII escaped, line endings included.
    /// </returns>
    public static string DescribeDifferences(ProcessResult upstream, ProcessResult snip)
    {
        ArgumentNullException.ThrowIfNull(upstream);
        ArgumentNullException.ThrowIfNull(snip);
        StringBuilder report = new();
        if (upstream.ExitCode != snip.ExitCode)
        {
            AppendLine(report, $"exit code: upstream {upstream.ExitCode}, snip {snip.ExitCode}");
        }

        AppendByteDifference(report, "stdout", upstream.StandardOutput.Span, snip.StandardOutput.Span, int.MaxValue);
        AppendByteDifference(report, "stderr", upstream.StandardError.Span, snip.StandardError.Span, int.MaxValue);
        return report.ToString();
    }

    /// <summary>Appends how two byte sequences differ, or nothing when they are the same.</summary>
    /// <param name="report">The report to append to.</param>
    /// <param name="name">What the bytes are, such as <c>stdout</c>.</param>
    /// <param name="upstream">The expected bytes.</param>
    /// <param name="snip">The actual bytes.</param>
    /// <param name="shownLineLength">The most characters shown of one differing line.</param>
    internal static void AppendByteDifference(
        StringBuilder report, string name, ReadOnlySpan<byte> upstream, ReadOnlySpan<byte> snip, int shownLineLength)
    {
        if (upstream.SequenceEqual(snip))
        {
            return;
        }

        List<string> upstreamLines = SplitIntoEscapedLines(upstream);
        List<string> snipLines = SplitIntoEscapedLines(snip);
        int shorter = Math.Min(upstreamLines.Count, snipLines.Count);
        int sameAtStart = CountWhile(shorter, index => upstreamLines[index] == snipLines[index]);
        int sameAtEnd = CountWhile(shorter - sameAtStart, index => upstreamLines[^(index + 1)] == snipLines[^(index + 1)]);

        AppendLine(report, $"{name}: upstream {upstream.Length} bytes, snip {snip.Length} bytes, first difference at byte {upstream.CommonPrefixLength(snip)}, line {sameAtStart + 1}");
        AppendChangedLines(report, '-', upstreamLines[sameAtStart..^sameAtEnd], shownLineLength);
        AppendChangedLines(report, '+', snipLines[sameAtStart..^sameAtEnd], shownLineLength);
    }

    private static int CountWhile(int limit, Func<int, bool> isSame)
    {
        int count = 0;
        while (count < limit && isSame(count))
        {
            count++;
        }

        return count;
    }

    private static void AppendChangedLines(StringBuilder report, char marker, List<string> lines, int shownLineLength)
    {
        foreach (string line in lines.Take(ShownLineLimit))
        {
            AppendLine(report, $"  {marker} {CutTo(line, shownLineLength)}");
        }

        if (lines.Count > ShownLineLimit)
        {
            AppendLine(report, $"  {marker} ... {lines.Count - ShownLineLimit} more lines");
        }
    }

    private static string CutTo(string line, int length) =>
        line.Length <= length ? line : string.Create(CultureInfo.InvariantCulture, $"{line[..length]} ... {line.Length - length} more characters");

    // Each line keeps its line feed, so a missing final one shows as a difference.
    private static List<string> SplitIntoEscapedLines(ReadOnlySpan<byte> bytes)
    {
        List<string> lines = [];
        while (!bytes.IsEmpty)
        {
            int lineFeed = bytes.IndexOf((byte)'\n');
            int length = lineFeed < 0 ? bytes.Length : lineFeed + 1;
            lines.Add(Escape(bytes[..length]));
            bytes = bytes[length..];
        }

        return lines;
    }

    /// <summary>Writes bytes as printable ASCII, every other byte escaped.</summary>
    /// <param name="bytes">The bytes to write.</param>
    /// <returns>The escaped text.</returns>
    internal static string Escape(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new(bytes.Length);
        foreach (byte value in bytes)
        {
            text.Append(value switch
            {
                (byte)'\n' => "\\n",
                (byte)'\r' => "\\r",
                (byte)'\t' => "\\t",
                (byte)'\\' => "\\\\",
                _ => PrintableOrHex(value),
            });
        }

        return text.ToString();
    }

    private static string PrintableOrHex(byte value) =>
        value is >= 0x20 and < 0x7f ? ((char)value).ToString() : string.Create(CultureInfo.InvariantCulture, $"\\x{value:x2}");

    // Line feeds on every platform, so the same difference always reads the same.
    private static void AppendLine(StringBuilder report, FormattableString line) =>
        report.Append(line.ToString(CultureInfo.InvariantCulture)).Append('\n');
}
