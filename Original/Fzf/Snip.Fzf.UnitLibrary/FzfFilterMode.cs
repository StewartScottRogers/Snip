using System.Text;
using Snip.Command.Abstractions;
using Snip.Fzf.Algorithm;
using Snip.Fzf.Filter;
using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf;

/// <summary>
/// fzf's headless mode, <c>-f</c>/<c>--filter</c>: maps the parsed options to the query and filter settings,
/// ranks standard input's lines against the filter query and prints the matches.
/// </summary>
internal static class FzfFilterMode
{
    /// <summary>
    /// Tells whether the options ask for what this mode does: a filter query, and
    /// <c>--with-nth</c>/<c>--accept-nth</c> given (if at all) as field ranges, not templates.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <returns><see langword="true"/> when <see cref="RunAsync"/> can answer them.</returns>
    public static bool Handles(FzfOptions options) =>
        options.Filter is not null
        && IsRangesOrAbsent(options.WithNth)
        && IsRangesOrAbsent(options.AcceptNth);

    /// <summary>Runs the filter: reads standard input whole, ranks it and writes the matches to standard output.</summary>
    /// <param name="options">Options <see cref="Handles"/> accepts.</param>
    /// <param name="invocation">Standard input, output and cancellation.</param>
    /// <returns>fzf's exit code: 0 when something matched, 1 when nothing did.</returns>
    public static async Task<int> RunAsync(FzfOptions options, SnipInvocation invocation)
    {
        string queryText = options.Filter!;
        FzfFieldDelimiter delimiter = FzfFieldDelimiter.FromOption(options.Delimiter);
        FzfQuery query = FzfQuery.Parse(queryText, QuerySettings(options, delimiter));
        string text = await invocation.Input.ReadToEndAsync(invocation.Cancellation).ConfigureAwait(false);
        using MemoryStream input = new(Encoding.UTF8.GetBytes(text));
        using MemoryStream output = new();
        int exitCode = await FzfFilter.RunAsync(input, output, query, queryText, FilterSettings(options, delimiter), invocation.Cancellation).ConfigureAwait(false);
        await invocation.Output.WriteAsync(Encoding.UTF8.GetString(output.GetBuffer(), 0, (int)output.Length)).ConfigureAwait(false);
        await invocation.Output.FlushAsync(invocation.Cancellation).ConfigureAwait(false);
        return exitCode;
    }

    /// <summary>
    /// The query settings fzf derives from the options. The match direction follows the first <c>begin</c> or
    /// <c>end</c> tiebreak, as in fzf; positions are always computed, since the filter ranks by the backtraced
    /// match start (ADR-0049).
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="delimiter">The field delimiter <c>--delimiter</c> gives.</param>
    /// <returns>The settings for <see cref="FzfQuery.Parse"/>.</returns>
    internal static FzfQuerySettings QuerySettings(FzfOptions options, FzfFieldDelimiter delimiter) => new()
    {
        Fuzzy = !options.Exact,
        FuzzyAlgorithm = options.Algorithm == FzfAlgorithm.V1 ? FzfFuzzyAlgorithm.V1 : FzfFuzzyAlgorithm.V2,
        Extended = options.Extended,
        CaseMode = options.CaseMode,
        Normalize = !options.Literal,
        Forward = options.Tiebreak.FirstOrDefault(t => t is FzfTiebreak.Begin or FzfTiebreak.End) != FzfTiebreak.End,
        WithPositions = true,
        Scheme = ScoringScheme.FromName(options.Scheme.ToString().ToLowerInvariant())!,
        Nth = options.Nth,
        Delimiter = delimiter,
    };

    /// <summary>The filter settings the options give.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="delimiter">The field delimiter <c>--delimiter</c> gives.</param>
    /// <returns>The settings for <see cref="FzfFilter.RunAsync"/>.</returns>
    internal static FzfFilterSettings FilterSettings(FzfOptions options, FzfFieldDelimiter delimiter) => new()
    {
        Sort = options.Sort,
        Tiebreak = options.Tiebreak,
        Tac = options.Tac,
        Read0 = options.Read0,
        Print0 = options.Print0,
        PrintQuery = options.PrintQuery,
        HeaderLines = options.HeaderLines,
        Tail = options.Tail,
        WithNth = options.WithNth?.Ranges ?? [],
        AcceptNth = options.AcceptNth?.Ranges ?? [],
        Delimiter = delimiter,
        Ansi = options.Ansi,
    };

    private static bool IsRangesOrAbsent(FzfFieldSelection? selection) => selection is null || selection.Ranges is not null;
}
