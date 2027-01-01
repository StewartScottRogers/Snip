using System.Buffers;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// fzf 0.76.0's streaming filter (<c>streamingFilter</c> in <c>src/core.go</c>): takes the input piece by piece and gives the matches
/// each piece completes, in input order. Between two pieces it keeps only the record that has not ended yet, so an input without end
/// takes no more memory than its longest record.
/// </summary>
/// <param name="query">The parsed query.</param>
/// <param name="settings">How candidates are read and printed.</param>
/// <param name="onWindows">Whether fzf runs on Windows, where a carriage return before a newline is dropped.</param>
internal sealed class FzfStreamingFilter(FzfQuery query, FzfFilterSettings settings, bool onWindows)
{
    private readonly byte delimiter = settings.Read0 ? (byte)0 : (byte)'\n';
    private readonly ArrayBufferWriter<byte> unfinished = new();
    private int headerLinesLeft = settings.HeaderLines;
    private int recordsRead;
    private FzfCarriedColour carried = FzfCarriedColour.None;

    /// <summary>Tells whether fzf matches each line as it is read, which it does only without sorting, <c>--tac</c>, <c>--sync</c> and <c>--bench</c>. It then ignores <c>--tail</c>.</summary>
    /// <param name="settings">The filter settings.</param>
    /// <returns><see langword="true"/> when this filter gives fzf's output.</returns>
    public static bool Handles(FzfFilterSettings settings) => settings is { Sort: false, Tac: false, Sync: false } && settings.Bench == TimeSpan.Zero;

    /// <summary>Takes the next bytes of the input.</summary>
    /// <param name="piece">The bytes.</param>
    /// <param name="cancellationToken">Stops the matching.</param>
    /// <returns>The matches among the records that end in them.</returns>
    public IReadOnlyList<FzfFilterItem> Take(ReadOnlySpan<byte> piece, CancellationToken cancellationToken)
    {
        int length = piece.LastIndexOf(delimiter) + 1;
        if (length == 0)
        {
            unfinished.Write(piece);
            return [];
        }

        unfinished.Write(piece[..length]);
        IReadOnlyList<FzfFilterItem> matches = TakeLast(cancellationToken);
        unfinished.Write(piece[length..]);
        return matches;
    }

    /// <summary>Takes what is left once the input has ended: a last record without an end.</summary>
    /// <param name="cancellationToken">Stops the matching.</param>
    /// <returns>That record when it matches, otherwise nothing.</returns>
    public IReadOnlyList<FzfFilterItem> TakeLast(CancellationToken cancellationToken)
    {
        IReadOnlyList<byte[]> records = FzfCandidateReader.Split(unfinished.WrittenSpan, settings.Read0, onWindows);
        unfinished.ResetWrittenCount();
        IReadOnlyList<FzfFilterItem> items = FzfFilterItem.CreateAll(records, settings, recordsRead, ref carried);
        recordsRead += records.Count;
        int headerLines = Math.Min(headerLinesLeft, records.Count);
        headerLinesLeft -= headerLines;
        List<FzfFilterItem> matches = [];
        foreach (FzfFilterItem item in items.Skip(headerLines))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (query.Match(item.MatchText) is not null)
            {
                matches.Add(item);
            }
        }

        return matches;
    }
}
