using System.Text;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

/// <summary>
/// fzf 0.76.0's headless filter (<c>--filter</c>), translated from <c>src/core.go</c>: reads every candidate, prints the
/// matches in fzf's order and returns fzf's exit code.
/// </summary>
public static class FzfFilter
{
    /// <summary>Exit code when at least one candidate matched.</summary>
    public const int MatchedExitCode = 0;

    /// <summary>Exit code when no candidate matched.</summary>
    public const int NoMatchExitCode = 1;

    /// <summary>Reads candidates from <paramref name="input"/>, writes the query (when asked) and the ranked matches to <paramref name="output"/>.</summary>
    /// <param name="input">The candidates, one per line (or per NUL with <see cref="FzfFilterSettings.Read0"/>).</param>
    /// <param name="output">Where the query and the matches are written.</param>
    /// <param name="query">The parsed query. Parse it with <see cref="FzfQuerySettings.WithPositions"/> on: fzf ranks by where the best match begins, which the query reports only with positions.</param>
    /// <param name="queryText">The query as given, printed by <see cref="FzfFilterSettings.PrintQuery"/>.</param>
    /// <param name="settings">How candidates are read, ranked and printed.</param>
    /// <param name="cancellationToken">Cancels reading and writing.</param>
    /// <returns><see cref="MatchedExitCode"/> when anything matched, otherwise <see cref="NoMatchExitCode"/>.</returns>
    public static async Task<int> RunAsync(Stream input, Stream output, FzfQuery query, string queryText, FzfFilterSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(queryText);
        ArgumentNullException.ThrowIfNull(settings);
        using MemoryStream buffer = new();
        await input.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<byte[]> records = FzfCandidateReader.Split(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), settings.Read0, OperatingSystem.IsWindows());
        IReadOnlyList<FzfFilterItem> items = FzfFilterItem.CreateAll(records, settings);
        IReadOnlyList<FzfFilterItem> candidates = FzfCandidateReader.SelectCandidates(items, settings.HeaderLines, AppliedTail(settings), query.IsEmpty);
        IReadOnlyList<FzfFilterItem> matches = FzfMatchOrder.Select(candidates, query, settings);
        byte terminator = settings.Print0 ? (byte)0 : (byte)'\n';
        using MemoryStream printed = new();
        if (settings.PrintQuery)
        {
            WriteRecord(printed, Encoding.UTF8.GetBytes(queryText), terminator);
        }

        foreach (FzfFilterItem match in matches)
        {
            WriteRecord(printed, match.Printed, terminator);
        }

        await output.WriteAsync(printed.GetBuffer().AsMemory(0, (int)printed.Length), cancellationToken).ConfigureAwait(false);
        await output.FlushAsync(cancellationToken).ConfigureAwait(false);
        return matches.Count > 0 ? MatchedExitCode : NoMatchExitCode;
    }

    // Without --sort, --tac or --sync fzf matches each line as it is read (its streaming filter), which never applies --tail.
    private static int? AppliedTail(FzfFilterSettings settings) => settings is { Sort: false, Tac: false, Sync: false } ? null : settings.Tail;

    private static void WriteRecord(MemoryStream printed, byte[] record, byte terminator)
    {
        printed.Write(record);
        printed.WriteByte(terminator);
    }
}
