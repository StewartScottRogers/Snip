using System.Text;
using Snip.Command.Abstractions;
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
        FzfQuery query = FzfQuery.Parse(queryText, FzfQuerySettings.From(options));
        string text = await invocation.Input.ReadToEndAsync(invocation.Cancellation).ConfigureAwait(false);
        using MemoryStream input = new(Encoding.UTF8.GetBytes(text));
        using MemoryStream output = new();
        int exitCode = await FzfFilter.RunAsync(input, output, query, queryText, FzfFilterSettings.From(options), invocation.Cancellation).ConfigureAwait(false);
        await invocation.Output.WriteAsync(Encoding.UTF8.GetString(output.GetBuffer(), 0, (int)output.Length)).ConfigureAwait(false);
        await invocation.Output.FlushAsync(invocation.Cancellation).ConfigureAwait(false);
        return exitCode;
    }

    private static bool IsRangesOrAbsent(FzfFieldSelection? selection) => selection is null || selection.Ranges is not null;
}
