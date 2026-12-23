namespace Snip.Fzf.Filter;

/// <summary>Splits fzf's input into candidates, as fzf 0.76.0's <c>src/reader.go</c> and <c>--header-lines</c>/<c>--tail</c> do.</summary>
internal static class FzfCandidateReader
{
    /// <summary>
    /// Splits the input at each newline (or NUL with <paramref name="readZero"/>). On Windows a carriage return before a
    /// newline is dropped, as fzf does only there; an empty piece after the last delimiter is not a candidate.
    /// </summary>
    /// <param name="input">The whole input.</param>
    /// <param name="readZero">Whether NUL, not newline, ends a candidate.</param>
    /// <param name="onWindows">Whether fzf runs on Windows, where a carriage return before a newline is dropped.</param>
    /// <returns>Each candidate's bytes, in input order.</returns>
    public static IReadOnlyList<byte[]> Split(ReadOnlySpan<byte> input, bool readZero, bool onWindows)
    {
        byte delimiter = readZero ? (byte)0 : (byte)'\n';
        bool trimsCarriageReturn = onWindows && !readZero;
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

            records.Add((trimsCarriageReturn ? TrimCarriageReturn(rest[..end]) : rest[..end]).ToArray());
            rest = rest[(end + 1)..];
        }

        return records;
    }

    // On Windows a carriage return before a newline belongs to the line ending, not the candidate.
    private static ReadOnlySpan<byte> TrimCarriageReturn(ReadOnlySpan<byte> record) =>
        record.EndsWith("\r"u8) ? record[..^1] : record;

    /// <summary>
    /// Keeps the last <paramref name="tail"/> records when given, header lines included, as fzf's
    /// <c>ChunkList.Snapshot</c> does, then drops the header lines. A query drops the records among the first
    /// <paramref name="headerLines"/> read; an empty query (fzf's <c>PassMerger</c>) drops that many from the first
    /// record kept, so when <c>--tail</c> drops records the header lines still hide that many candidates.
    /// </summary>
    /// <typeparam name="TRecord">What stands for a record.</typeparam>
    /// <param name="records">Every input record.</param>
    /// <param name="headerLines">How many leading records are a header.</param>
    /// <param name="tail">How many last records to keep, or <see langword="null"/> for all.</param>
    /// <param name="emptyQuery">Whether the query has no term.</param>
    /// <returns>The candidates.</returns>
    public static IReadOnlyList<TRecord> SelectCandidates<TRecord>(IReadOnlyList<TRecord> records, int headerLines, int? tail, bool emptyQuery)
    {
        int firstKept = tail is int count ? Math.Max(0, records.Count - count) : 0;
        long skipped = emptyQuery ? (long)firstKept + headerLines : Math.Max(firstKept, headerLines);
        return [.. records.Skip((int)Math.Min(skipped, int.MaxValue))];
    }
}
