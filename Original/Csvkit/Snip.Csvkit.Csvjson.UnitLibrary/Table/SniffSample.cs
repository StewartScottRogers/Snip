using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// The sample agate 1.14.2's <c>Table.from_csv</c> sniffs the dialect from (agate/table/from_csv.py lines 65-80),
/// after <c>-K</c> has skipped lines with <c>readline</c>.
/// </summary>
internal static class SniffSample
{
    /// <summary>The bytes <c>TextIOWrapper.readline</c> takes from standard input's buffer at a time (<c>_CHUNK_SIZE</c>).</summary>
    public const int ChunkSize = 8192;

    /// <summary>The most bytes one read of a pipe gives <c>BufferedReader.peek</c>, as from_csv.py's comment (lines 72-75) puts it.</summary>
    public const int PeekSize = 65536;

    private static readonly Encoding Utf8Ignoring = Encoding.GetEncoding("utf-8", EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(string.Empty));

    /// <summary>
    /// The sample: with no limit (<c>-y -1</c>), the whole rest of the input; from a file, the next
    /// <paramref name="limit"/> characters (<c>f.read(sniff_limit)</c>); from standard input,
    /// <c>sys.stdin.buffer.peek(sniff_limit).decode(encoding, 'ignore')[:sniff_limit]</c>: the bytes after those
    /// <c>readline</c> already took into the text layer, a whole number of chunks once any line was skipped.
    /// </summary>
    /// <param name="skipped">The skipped lines' text.</param>
    /// <param name="rest">The text after them.</param>
    /// <param name="isStandardInput">Whether the input is standard input.</param>
    /// <param name="limit">The sniff limit, positive; <see langword="null"/> for none.</param>
    /// <returns>The sample.</returns>
    public static string Take(string skipped, string rest, bool isStandardInput, BigInteger? limit)
    {
        if (limit is not BigInteger count)
        {
            return rest;
        }

        string available = isStandardInput ? Peek(skipped, rest) : rest;
        return FirstCodePoints(available, count);
    }

    private static string Peek(string skipped, string rest)
    {
        byte[] skippedBytes = Encoding.UTF8.GetBytes(skipped);
        byte[] allBytes = Encoding.UTF8.GetBytes(skipped + rest);
        int consumed = (skippedBytes.Length + ChunkSize - 1) / ChunkSize * ChunkSize;
        int start = Math.Min(consumed, allBytes.Length);
        int window = Math.Min(consumed == 0 ? PeekSize : ChunkSize, allBytes.Length - start);
        return Utf8Ignoring.GetString(allBytes, start, window);
    }

    private static string FirstCodePoints(string text, BigInteger count) =>
        string.Concat(text.EnumerateRunes().Take((int)BigInteger.Min(count, int.MaxValue)));
}
