using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions.ItemInfo;

/// <summary>Shows the box about the selected item, as gdu's <c>showInfo</c>. It does nothing where there is no row.</summary>
internal sealed class ItemInfoAction : IKeyAction
{
    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (ItemOfSelectedRow(session.Browser) is { } item)
        {
            session.OpenPage(new ItemInfoPage(session, item));
        }
    }

    /// <summary>The item the box is about: the selected one, the directory above on the <c>/..</c> row, none where there is no row.</summary>
    /// <param name="browser">What is listed.</param>
    public static DiskItem? ItemOfSelectedRow(DirectoryBrowser browser) =>
        browser.SelectedRow < browser.Rows.Count ? browser.Rows[browser.SelectedRow].Item ?? browser.Current!.Parent : null;
}
