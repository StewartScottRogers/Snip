using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions.Filtering;

/// <summary>Opens a filter's input line in the footer, or goes back to it when it is open, as gdu's <c>showFilter</c>.</summary>
/// <param name="kind">Which filter.</param>
internal sealed class FilterAction(ListingFilterKind kind) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.Current is not null)
        {
            session.StateOf<FilterState>().LinesOf(session).TypeInto(kind);
        }
    }
}
