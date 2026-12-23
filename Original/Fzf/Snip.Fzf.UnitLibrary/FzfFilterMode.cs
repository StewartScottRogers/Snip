using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf;

/// <summary>
/// fzf's headless mode, <c>-f</c>/<c>--filter</c>: maps the parsed options to the query and filter settings,
/// ranks the candidates against the filter query and prints the matches.
/// </summary>
/// <param name="system">The machine, for the candidates (<see cref="FzfFilterCandidates"/>).</param>
internal sealed class FzfFilterMode(FzfFinderSystem system)
{
    /// <summary>Tells whether the options ask for what this mode does: a filter query.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns><see langword="true"/> when <see cref="RunAsync"/> can answer them.</returns>
    public static bool Handles(FzfOptions options) => options.Filter is not null;

    /// <summary>Runs the filter: reads every candidate, ranks them and writes the matches to standard output.</summary>
    /// <param name="options">Options <see cref="Handles"/> accepts.</param>
    /// <param name="invocation">Standard input, output and cancellation.</param>
    /// <returns>fzf's exit code: 0 when something matched, 1 when nothing did.</returns>
    public async Task<int> RunAsync(FzfOptions options, SnipInvocation invocation)
    {
        string queryText = options.Filter!;
        FzfQuery query = FzfQuery.Parse(queryText, FzfQuerySettings.From(options));
        FzfFilterCandidates candidates = await FzfFilterCandidates.ReadAsync(system, options, invocation).ConfigureAwait(false);
        FzfFilterSettings settings = FzfFilterSettings.From(options) with { Read0 = candidates.EndWithNul };
        using MemoryStream output = new();
        int exitCode = await FzfFilter.RunAsync(candidates.Bytes, output, query, queryText, settings, invocation.Cancellation).ConfigureAwait(false);
        await invocation.Output.WriteAsync(Encoding.UTF8.GetString(output.GetBuffer(), 0, (int)output.Length)).ConfigureAwait(false);
        await invocation.Output.FlushAsync(invocation.Cancellation).ConfigureAwait(false);
        return exitCode;
    }
}
