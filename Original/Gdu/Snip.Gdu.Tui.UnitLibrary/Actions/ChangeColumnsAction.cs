using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions;

/// <summary>Changes which columns or sizes the listing shows.</summary>
/// <param name="change">Gives the new choice from the present one.</param>
internal sealed class ChangeColumnsAction(Func<ListingColumns, ListingColumns> change) : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session) => session.Browser.ChangeColumns(change(session.Browser.Columns));
}
