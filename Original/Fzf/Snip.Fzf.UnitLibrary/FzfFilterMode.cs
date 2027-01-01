using Snip.Command.Abstractions;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf;

/// <summary>
/// fzf's headless mode, <c>-f</c>/<c>--filter</c>: maps the parsed options to the query and filter settings,
/// matches the candidates against the filter query and prints the matches.
/// </summary>
/// <param name="system">The machine, for the candidates (<see cref="FzfFilterCandidates"/>).</param>
internal sealed class FzfFilterMode(FzfFinderSystem system)
{
    /// <summary>Tells whether the options ask for what this mode does: a filter query.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns><see langword="true"/> when <see cref="RunAsync"/> can answer them.</returns>
    public static bool Handles(FzfOptions options) => options.Filter is not null;

    /// <summary>Runs the filter: reads the candidates and writes the matches to standard output, in the order and at the moments fzf does.</summary>
    /// <param name="options">Options <see cref="Handles"/> accepts.</param>
    /// <param name="invocation">Standard input, output and cancellation.</param>
    /// <returns>fzf's exit code: 0 when something matched, 1 when nothing did.</returns>
    public Task<int> RunAsync(FzfOptions options, SnipInvocation invocation)
    {
        string queryText = options.Filter!;
        FzfQuery query = FzfQuery.Parse(queryText, FzfQuerySettings.From(options));
        FzfFilterSettings settings = FzfFilterSettings.From(options);
        FzfFilterCandidates candidates = new(
            system,
            options,
            (input, endWithNul, cancellationToken) => FzfFilter.RunAsync(input, invocation.Output, query, queryText, settings with { Read0 = endWithNul }, cancellationToken, system.Clock));
        return candidates.FilterAsync(invocation);
    }
}
