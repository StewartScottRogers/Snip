namespace Snip.Fzf.Filter;

/// <summary>Splits fzf's input into candidates, as fzf 0.76.0's <c>src/reader.go</c> and <c>--header-lines</c>/<c>--tail</c> do.</summary>
internal static class FzfCandidateReader
{
    /// <summary>
    /// Splits the input at each newline (or NUL with <paramref name="readZero"/>). A carriage return before a newline is
    /// dropped; an empty piece after the last delimiter is not a candidate.
    /// </summary>
    /// <param name="input">The whole input.</param>
    /// <param name="readZero">Whether NUL, not newline, ends a candidate.</param>
    /// <returns>Each candidate's bytes, in input order.</returns>
    public static IReadOnlyList<byte[]> Split(ReadOnlySpan<byte> input, bool readZero)
    {
        byte delimiter = readZero ? (byte)0 : (byte)'\n';
        List<byte[]> records = [];
        ReadOnlySpan<byte> rest = input;
        while (!rest.IsEmpty)
        {
            int end = rest.IndexOf(delimiter);
            if (end < 0)
            {
                records.Add(rest.ToArray());
                break;
            }

            records.Add(TrimCarriageReturn(rest[..end], readZero).ToArray());
            rest = rest[(end + 1)..];
        }

        return records;
    }

    // A carriage return before a newline belongs to the line ending, not the candidate.
    private static ReadOnlySpan<byte> TrimCarriageReturn(ReadOnlySpan<byte> record, bool readZero) =>
        !readZero && record.EndsWith("\r"u8) ? record[..^1] : record;

    /// <summary>Drops the header lines, then keeps only the last <paramref name="tail"/> candidates when given.</summary>
    /// <param name="records">Every input record.</param>
    /// <param name="headerLines">How many leading records are a header.</param>
    /// <param name="tail">How many last candidates to keep, or <see langword="null"/> for all.</param>
    /// <returns>The candidates.</returns>
    public static IReadOnlyList<byte[]> SelectCandidates(IReadOnlyList<byte[]> records, int headerLines, int? tail)
    {
        IEnumerable<byte[]> candidates = records.Skip(headerLines);
        return tail is int count ? [.. candidates.TakeLast(count)] : [.. candidates];
    }
}
