using System.Numerics;
using System.Text;

namespace Snip.Csvkit.Csvsort;

/// <summary>
/// The sample agate 1.14.2's <c>Table.from_csv</c> sniffs (<c>agate/table/from_csv.py</c> lines 63-80), taken
/// after the <c>-K</c> lines were read with <c>readline</c>.
/// </summary>
internal static class AgateSniffSample
{
    /// <summary>
    /// The size of the chunks CPython's <c>TextIOWrapper</c> reads from its buffer (<c>_CHUNK_SIZE</c>), each with
    /// one raw read that bypasses the buffer (<c>BufferedReader.read1</c> on an empty buffer).
    /// </summary>
    internal const int TextChunkSize = 8192;

    private static readonly Encoding Utf8IgnoringErrors = Encoding.GetEncoding("utf-8", EncoderFallback.ReplacementFallback, new DecoderReplacementFallback(string.Empty));

    /// <summary>
    /// The sample: with no limit (<c>-y -1</c>), all that is left; from a file, the next <paramref name="sniffLimit"/>
    /// characters (<c>f.read(sniff_limit)</c>); from standard input, <c>f.buffer.peek(sniff_limit)</c> decoded with
    /// <c>errors='ignore'</c> and cut to the limit. <c>peek</c> sees only what the text layer has not taken from the
    /// raw stream, so after <c>-K</c> read a line it starts at the next 8,192-byte chunk boundary, and is empty when
    /// the input was shorter.
    /// </summary>
    /// <param name="lines">Every input line, each with its line ending.</param>
    /// <param name="skippedLines">How many lines <c>-K</c> read.</param>
    /// <param name="isStandardInput">Whether the input is standard input.</param>
    /// <param name="sniffLimit">The limit in characters, positive, or <see langword="null"/> for none.</param>
    /// <returns>The sample.</returns>
    public static string Take(IReadOnlyList<string> lines, int skippedLines, bool isStandardInput, BigInteger? sniffLimit)
    {
        string remaining = string.Concat(lines.Skip(skippedLines));
        if (sniffLimit is not BigInteger limit)
        {
            return remaining;
        }

        string text = isStandardInput && skippedLines > 0 ? AfterConsumedChunks(lines, skippedLines) : remaining;
        return FirstCodePoints(text, limit);
    }

    /// <summary>The bytes after the chunks <c>readline</c> took to read the skipped lines, decoded ignoring a split character.</summary>
    private static string AfterConsumedChunks(IReadOnlyList<string> lines, int skippedLines)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(string.Concat(lines));
        long skippedBytes = Encoding.UTF8.GetByteCount(string.Concat(lines.Take(skippedLines)));
        long consumed = Math.Min((skippedBytes + TextChunkSize - 1) / TextChunkSize * TextChunkSize, bytes.Length);
        return Utf8IgnoringErrors.GetString(bytes, (int)consumed, bytes.Length - (int)consumed);
    }

    /// <summary><c>text[:limit]</c>, counting code points as Python's <c>str</c> does.</summary>
    private static string FirstCodePoints(string text, BigInteger limit)
    {
        int end = 0;
        for (BigInteger taken = BigInteger.Zero; taken < limit && end < text.Length; taken++)
        {
            end += char.IsHighSurrogate(text[end]) && end + 1 < text.Length && char.IsLowSurrogate(text[end + 1]) ? 2 : 1;
        }

        return text[..end];
    }
}
