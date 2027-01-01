using System.Text;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// fzf 0.76.0's headless filter (<c>--filter</c>), translated from <c>src/core.go</c>: reads the candidates, prints the
/// matches in fzf's order and returns fzf's exit code.
/// </summary>
public static class FzfFilter
{
    /// <summary>Exit code when at least one candidate matched.</summary>
    public const int MatchedExitCode = 0;

    /// <summary>Exit code when no candidate matched.</summary>
    public const int NoMatchExitCode = 1;

    // fzf's readerBufferSize.
    private const int ReadBufferSize = 64 * 1024;

    /// <summary>
    /// Writes the query (when asked) and the matches among the candidates of <paramref name="input"/> to <paramref name="output"/>.
    /// Without <see cref="FzfFilterSettings.Sort"/>, <see cref="FzfFilterSettings.Tac"/> and <see cref="FzfFilterSettings.Sync"/> the
    /// matches among what each read gives are written before the next read; otherwise all are written, ranked, once the input has ended.
    /// </summary>
    /// <param name="input">The candidates, one per line (or per NUL with <see cref="FzfFilterSettings.Read0"/>).</param>
    /// <param name="output">Where the query and the matches are written, as text: bytes that are not UTF-8 become U+FFFD. Each write is flushed.</param>
    /// <param name="query">The parsed query. Parse it with <see cref="FzfQuerySettings.WithPositions"/> on: fzf ranks by where the best match begins, which the query reports only with positions.</param>
    /// <param name="queryText">The query as given, printed by <see cref="FzfFilterSettings.PrintQuery"/>.</param>
    /// <param name="settings">How candidates are read, ranked and printed.</param>
    /// <param name="cancellationToken">Cancels reading, matching and writing.</param>
    /// <param name="clock">Times <see cref="FzfFilterSettings.Bench"/>; the system's when left out.</param>
    /// <returns><see cref="MatchedExitCode"/> when anything matched, otherwise <see cref="NoMatchExitCode"/>. With a positive <see cref="FzfFilterSettings.Bench"/>, <see cref="MatchedExitCode"/>.</returns>
    public static async Task<int> RunAsync(Stream input, TextWriter output, FzfQuery query, string queryText, FzfFilterSettings settings, CancellationToken cancellationToken, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(queryText);
        ArgumentNullException.ThrowIfNull(settings);
        if (settings.PrintQuery)
        {
            await PrintAsync(output, [Encoding.UTF8.GetBytes(queryText)], settings, cancellationToken).ConfigureAwait(false);
        }

        bool matched = FzfStreamingFilter.Handles(settings)
            ? await PrintMatchesAsReadAsync(input, output, query, settings, cancellationToken).ConfigureAwait(false)
            : await PrintRankedMatchesAsync(input, output, query, settings, clock ?? TimeProvider.System, cancellationToken).ConfigureAwait(false);
        return matched ? MatchedExitCode : NoMatchExitCode;
    }

    private static async Task<bool> PrintMatchesAsReadAsync(Stream input, TextWriter output, FzfQuery query, FzfFilterSettings settings, CancellationToken cancellationToken)
    {
        FzfStreamingFilter filter = new(query, settings, OperatingSystem.IsWindows());
        byte[] buffer = new byte[ReadBufferSize];
        bool matched = false;
        int count;
        do
        {
            count = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            IReadOnlyList<FzfFilterItem> matches = count > 0 ? filter.Take(buffer.AsSpan(0, count), cancellationToken) : filter.TakeLast(cancellationToken);
            matched |= matches.Count > 0;
            await PrintAsync(output, matches.Select(match => match.Printed), settings, cancellationToken).ConfigureAwait(false);
        }
        while (count > 0);

        return matched;
    }

    private static async Task<bool> PrintRankedMatchesAsync(Stream input, TextWriter output, FzfQuery query, FzfFilterSettings settings, TimeProvider clock, CancellationToken cancellationToken)
    {
        long started = clock.GetTimestamp();
        using MemoryStream buffer = new();
        await input.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<byte[]> records = FzfCandidateReader.Split(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), settings.Read0, OperatingSystem.IsWindows());
        FzfCarriedColour carried = FzfCarriedColour.None;
        IReadOnlyList<FzfFilterItem> items = FzfFilterItem.CreateAll(records, settings, firstIndex: 0, ref carried);
        IReadOnlyList<FzfFilterItem> candidates = FzfCandidateReader.SelectCandidates(items, settings.HeaderLines, settings.Tail, query.IsEmpty);
        if (settings.Bench > TimeSpan.Zero)
        {
            // fzf counts every record it kept, header lines included, and reports success whether or not one matched.
            string timings = FzfBench.Run(
                () => FzfMatchOrder.Select(candidates, query, settings, cancellationToken).Count,
                Math.Min(items.Count, settings.Tail ?? items.Count),
                settings.Bench,
                clock.GetElapsedTime(started),
                clock,
                cancellationToken);
            await output.WriteAsync(timings.AsMemory(), cancellationToken).ConfigureAwait(false);
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }

        IReadOnlyList<FzfFilterItem> matches = FzfMatchOrder.Select(candidates, query, settings, cancellationToken);
        await PrintAsync(output, matches.Select(match => match.Printed), settings, cancellationToken).ConfigureAwait(false);
        return matches.Count > 0;
    }

    // One write for all the records at hand: a write for each would cost far more on a large input, and nothing waits longer for it.
    private static async Task PrintAsync(TextWriter output, IEnumerable<byte[]> records, FzfFilterSettings settings, CancellationToken cancellationToken)
    {
        using MemoryStream printed = new();
        foreach (byte[] record in records)
        {
            printed.Write(record);
            printed.WriteByte(settings.Print0 ? (byte)0 : (byte)'\n');
        }

        if (printed.Length > 0)
        {
            await output.WriteAsync(Encoding.UTF8.GetString(printed.GetBuffer(), 0, (int)printed.Length).AsMemory(), cancellationToken).ConfigureAwait(false);
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
