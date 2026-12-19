using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

/// <summary>
/// What an accept or abort action asks the finder to do as it ends: which lines to print and the exit code, as fzf
/// 0.76.0's <c>output</c> and its exit requests decide (measured under a pseudo-terminal, 2026-12-18).
/// </summary>
/// <param name="Kind">How the finder ends.</param>
/// <param name="Query">The query as typed when the action ran.</param>
/// <param name="Items">The items to print, in order: the marked items in the order they were marked, else the item under the cursor.</param>
/// <param name="PressedKey">The <c>--expect</c> key that ended the finder, as spelled (<see cref="Snip.Fzf.Options.Typed.Binding.FzfExpectedKey.Spelling"/>), or <see langword="null"/> when an action did.</param>
public sealed record FzfExitRequest(FzfExitKind Kind, string Query, IReadOnlyList<FzfSessionItem> Items, string? PressedKey)
{
    /// <summary>Gets the request <c>abort</c> makes: nothing printed, exit code 130.</summary>
    public static FzfExitRequest Abort { get; } = new(FzfExitKind.Aborted, string.Empty, [], null);

    /// <summary>Gets the exit code fzf ends with: 0 accepted, 1 nothing to accept, 130 aborted.</summary>
    public int ExitCode => Kind switch
    {
        FzfExitKind.NoMatch => 1,
        FzfExitKind.Aborted => 130,
        _ => 0,
    };

    /// <summary>
    /// The request <c>accept</c> makes, or an <c>--expect</c> key with <paramref name="pressedKey"/>: the marked items, or
    /// the item under the cursor when none is marked (fzf's <c>output</c>); with neither, exit code 1.
    /// </summary>
    /// <param name="selection">The cursor and marks.</param>
    /// <param name="query">The query as typed.</param>
    /// <param name="pressedKey">The <c>--expect</c> key's spelling, or <see langword="null"/> when an action accepts.</param>
    /// <returns>The request.</returns>
    public static FzfExitRequest Accept(FzfSelection selection, string query, string? pressedKey = null)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(query);
        IReadOnlyList<FzfSessionItem> items = selection.MarkedCount > 0 ? selection.Marks : CurrentOf(selection);
        return new(items.Count > 0 ? FzfExitKind.Accepted : FzfExitKind.NoMatch, query, items, pressedKey);
    }

    /// <summary>The request <c>accept-or-print-query</c> makes with nothing to accept: the query alone, exit code 0.</summary>
    /// <param name="query">The query as typed.</param>
    /// <returns>The request.</returns>
    public static FzfExitRequest PrintQuery(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return new(FzfExitKind.PrintQuery, query, [], null);
    }

    /// <summary>
    /// The lines fzf prints before <see cref="Items"/>, in its order: the query under <c>--print-query</c>, then under
    /// <c>--expect</c> the key that ended the finder, empty when an action did. <see cref="FzfExitKind.PrintQuery"/>
    /// prints the query alone, whatever the options; <see cref="FzfExitKind.Aborted"/> prints nothing.
    /// </summary>
    /// <param name="printQuery">Whether <c>--print-query</c> is on.</param>
    /// <param name="expectsKeys">Whether any <c>--expect</c> key is given.</param>
    /// <returns>The lines, without line ends.</returns>
    public IReadOnlyList<string> LinesBeforeItems(bool printQuery, bool expectsKeys) => Kind switch
    {
        FzfExitKind.PrintQuery => [Query],
        FzfExitKind.Aborted => [],
        _ => [.. printQuery ? [Query] : Array.Empty<string>(), .. expectsKeys ? [PressedKey ?? string.Empty] : Array.Empty<string>()],
    };

    private static IReadOnlyList<FzfSessionItem> CurrentOf(FzfSelection selection) =>
        selection.Current is FzfMatchedItem current ? [current.Item] : [];
}
