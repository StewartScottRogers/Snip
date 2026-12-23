using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions.Marking;

/// <summary>Which of the listed items the marks stand for, and changing the marks (<see cref="DirectoryBrowser.MarkedItems"/>).</summary>
internal static class MarkedItemSelection
{
    /// <summary>Gives the marked items that are listed, in the order of the rows. A mark on anything else stands for nothing.</summary>
    /// <param name="browser">The listing.</param>
    public static IReadOnlyList<DiskItem> MarkedRows(this DirectoryBrowser browser) =>
        [.. browser.Rows.Select(row => row.Item).OfType<DiskItem>().Where(browser.MarkedItems.Contains)];

    /// <summary>Gives what a key that changes the disk acts on: the marked items that are listed, or the selected item when nothing is marked.</summary>
    /// <param name="browser">The listing.</param>
    public static IReadOnlyList<DiskItem> MarkedOrSelectedItems(this DirectoryBrowser browser)
    {
        if (browser.MarkedItems.Count > 0)
        {
            return browser.MarkedRows();
        }

        return browser.SelectedItem is DiskItem selected ? [selected] : [];
    }

    /// <summary>Marks an item, or unmarks it.</summary>
    /// <param name="browser">The listing.</param>
    /// <param name="item">The item.</param>
    public static void ToggleMark(this DirectoryBrowser browser, DiskItem item)
    {
        if (!browser.MarkedItems.Remove(item))
        {
            browser.MarkedItems.Add(item);
        }

        browser.ListFromTheTop();
    }

    /// <summary>Unmarks every item, keeping the selected row; does nothing when none is marked.</summary>
    /// <param name="browser">The listing.</param>
    public static void UnmarkAll(this DirectoryBrowser browser)
    {
        if (browser.MarkedItems.Count > 0)
        {
            browser.MarkedItems.Clear();
            browser.ListFromTheTop();
        }
    }

    // As gdu's showDir: the rows are scrolled anew, as little as shows the selected one.
    private static void ListFromTheTop(this DirectoryBrowser browser) => browser.ChangeColumns(browser.Columns);
}
