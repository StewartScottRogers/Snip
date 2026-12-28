using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;

namespace Snip.Gdu.Tui.Listing;

/// <summary>Which directory of the tree is listed, in what order, and which row is selected.</summary>
/// <param name="order">Sorts and names items.</param>
/// <param name="columns">What the listing shows at the start.</param>
internal sealed class DirectoryBrowser(DiskItemOrder order, ListingColumns columns)
{
    private readonly HashSet<int> ignoredRows = [];
    private DiskItem? listedTop;
    private List<ListingRow> rows = [];
    private int visibleRows;

    private int FirstItemRow => ListsParentRow ? 1 : 0;

    private bool ListsParentRow => !IsAtTop || ListsParentRowAtTop;

    /// <summary>
    /// Gets a value indicating whether the top of the tree has a <c>/..</c> row too, which leads nowhere: gdu's preview of a
    /// scan has one while the tree it previews is not the one listed before.
    /// </summary>
    public bool ListsParentRowAtTop { get; init; }

    /// <summary>Gets what joins the names of a chain of single directories that is one row (<c>--collapse-path</c>), or <see langword="null"/> when none is.</summary>
    public char? CollapsedNameSeparator { get; init; }

    /// <summary>Gets where the <c>/..</c> row leads, or <see langword="null"/> where there is none to show.</summary>
    public DiskItem? ParentRowItem => Current is null || IsAtTop ? null : CollapsedNameSeparator is not null ? CollapsedPath.ParentOf(Current) : Current.Parent;

    /// <summary>Gets what is listed: a directory, or a file scanned as the only root, which lists nothing; null before there is a tree.</summary>
    public DiskItem? Current { get; private set; }

    /// <summary>Gets a value indicating whether a browsed archive, or a directory in one, is listed (gdu's <c>isInArchive</c>).</summary>
    public bool ListsArchive => Current is DiskDirectory { IsOfArchive: true };

    /// <summary>Gets a value indicating whether the top of the tree is listed.</summary>
    public bool IsAtTop => Current == listedTop;

    /// <summary>Gets the listed directory's path, empty before there is a tree.</summary>
    public string CurrentPath => Current is null ? string.Empty : DiskItemOrder.IsVirtualTop(Current) ? DiskItemOrder.VirtualTopName : Current.FullPath;

    /// <summary>Gets the rows, in order.</summary>
    public IReadOnlyList<ListingRow> Rows => rows;

    /// <summary>Gets the index of the selected row.</summary>
    public int SelectedRow { get; private set; }

    /// <summary>Gets the selected item, or <see langword="null"/> on the <c>/..</c> row and where there is no row.</summary>
    public DiskItem? SelectedItem => SelectedRow < rows.Count ? rows[SelectedRow].Item : null;

    /// <summary>Gets the marked items of the listed directory; listing another directory unmarks them.</summary>
    public HashSet<DiskItem> MarkedItems { get; } = [];

    /// <summary>Gets the index of the first row shown.</summary>
    public int FirstVisibleRow { get; private set; }

    /// <summary>Gets what the listing shows.</summary>
    public ListingColumns Columns { get; private set; } = columns;

    /// <summary>Gets gdu's name of what the rows are sorted by, or what the config file calls it: any name gdu does not know sorts by disk usage.</summary>
    public string SortName { get; private set; } = NameOf(DiskSortKey.Size);

    /// <summary>Gets which way the rows are sorted.</summary>
    public DiskSortOrder SortOrder { get; private set; } = DiskSortOrder.Descending;

    /// <summary>Gets the filters in force; listing another directory closes them.</summary>
    public ListingFilters Filters { get; } = new(order);

    /// <summary>Gets the sums the footer shows.</summary>
    public ListingTotals Totals { get; private set; }

    /// <summary>Gets what each bar is a part of.</summary>
    public (long DiskUsage, long ApparentSize, long ItemCount) BarMaxima { get; private set; }

    /// <summary>Lists the top of a tree.</summary>
    /// <param name="root">The tree.</param>
    public void Show(DiskItem root)
    {
        listedTop = root;
        List(root);
    }

    /// <summary>Lists the top of the tree of a disk just chosen. As in gdu, a filter typed on the disk before stays in force; its line is still shown.</summary>
    /// <param name="root">The tree.</param>
    public void ShowDisk(DiskItem root)
    {
        Leave();
        ReplaceCurrent(root);
    }

    /// <summary>Drops the tree with its marks and ignored rows, so that no key reaches it any more.</summary>
    public void Leave()
    {
        ignoredRows.Clear();
        MarkedItems.Clear();
        Current = listedTop = null;
        Refresh();
        Select(0);
    }

    /// <summary>Lists the listed directory again after its items changed, keeping the selected row's index where there still is one.</summary>
    public void ListAgain()
    {
        Refresh();
        Select(SelectedRow);
    }

    /// <summary>Lists a new scan of the listed directory in its place, with the first row selected as gdu does.</summary>
    /// <param name="rescanned">The new scan, already in the tree where the old one was.</param>
    public void ReplaceCurrent(DiskItem rescanned)
    {
        if (IsAtTop)
        {
            listedTop = rescanned;
        }

        ListFromTheFirstRow(rescanned);
    }

    private void ListFromTheFirstRow(DiskItem item)
    {
        Current = item;
        Refresh();
        FirstVisibleRow = 0;
        SelectedRow = 0;
    }

    /// <summary>Gets the top of the tree that holds the listed directory, or <see langword="null"/> before there is a tree.</summary>
    public DiskItem? Top
    {
        get
        {
            DiskItem? top = Current;
            while (top?.Parent is not null)
            {
                top = top.Parent;
            }

            return top;
        }
    }

    /// <summary>Lists a new scan of the whole tree from its top, wherever the old one was listed. As in gdu, the filters and the ignored rows stay.</summary>
    /// <param name="root">The top of the new scan.</param>
    public void ReplaceTree(DiskItem root)
    {
        listedTop = root;
        ListFromTheFirstRow(root);
    }

    /// <summary>Lists the selected directory, or the parent when the <c>/..</c> row is selected; a file stays closed.</summary>
    public void OpenSelected()
    {
        if (SelectedRow >= rows.Count)
        {
            return;
        }

        switch (rows[SelectedRow].Item)
        {
            case null:
                OpenParent();
                break;
            case DiskDirectory directory:
                List(directory);
                break;
            default:
                break;
        }
    }

    /// <summary>Lists the parent directory with the one left selected; does nothing at the top.</summary>
    public void OpenParent()
    {
        if (ParentRowItem is not DiskItem parent)
        {
            return;
        }

        DiskItem left = Current!;
        List(parent);
        Select(RowLeadingTo(left, parent));
    }

    // gdu's fileItemSelected: it looks by name for the directory of the parent's that the one left is in, or is.
    private int RowLeadingTo(DiskItem left, DiskItem parent)
    {
        string name = order.BaseName(parent);
        DiskItem below = left;

        // The parent listed is above the directory left, so its name is met.
        while (order.BaseName(below.Parent!) != name)
        {
            below = below.Parent!;
        }

        string sought = order.BaseName(below);
        return rows.FindIndex(row => row.Item is not null && order.BaseName(row.Collapsed?.First ?? row.Item) == sought);
    }

    /// <summary>Sets the order a scan starts with.</summary>
    /// <param name="name">The name of what to sort by, empty for size.</param>
    /// <param name="order"><c>asc</c>; anything else is descending.</param>
    public void StartSortedBy(string name, string order)
    {
        SortName = name.Length == 0 ? NameOf(DiskSortKey.Size) : name;
        SortOrder = order == "asc" ? DiskSortOrder.Ascending : DiskSortOrder.Descending;
    }

    /// <summary>Sorts by a key: ascending at first, and the other way each time the same key is asked for again.</summary>
    /// <param name="key">The key.</param>
    public void SortBy(DiskSortKey key)
    {
        SortOrder = NameOf(key) == SortName && SortOrder == DiskSortOrder.Ascending ? DiskSortOrder.Descending : DiskSortOrder.Ascending;
        SortName = NameOf(key);
        Refresh();
        Select(0);
    }

    /// <summary>Changes what the listing shows, keeping the selected row's index.</summary>
    /// <param name="newColumns">What it shows from now on.</param>
    public void ChangeColumns(ListingColumns newColumns)
    {
        Columns = newColumns;
        Refresh();
        FirstVisibleRow = 0;
    }

    /// <summary>Leaves the selected item out of the totals, or takes it back in, and selects the next row.</summary>
    public void ToggleIgnored()
    {
        if (SelectedItem is null)
        {
            return;
        }

        if (!ignoredRows.Remove(SelectedRow))
        {
            ignoredRows.Add(SelectedRow);
        }

        Refresh();
        FirstVisibleRow = 0;
        Select(SelectedRow + 1);
    }

    /// <summary>Opens a filter that leaves every item so far, and unmarks the marked items, as gdu does.</summary>
    /// <param name="kind">Which filter.</param>
    public void OpenFilter(ListingFilterKind kind)
    {
        Filters[kind] = string.Empty;
        MarkedItems.Clear();
    }

    /// <summary>Changes a filter's text and lists what the filters leave from its first row, with nothing marked.</summary>
    /// <param name="kind">Which filter.</param>
    /// <param name="text">The text.</param>
    public void Filter(ListingFilterKind kind, string text)
    {
        Filters[kind] = text;
        ListFiltered();
    }

    /// <summary>Closes a filter and lists what is left without it from its first row, with nothing marked.</summary>
    /// <param name="kind">Which filter.</param>
    public void CloseFilter(ListingFilterKind kind)
    {
        Filters.Close(kind);
        ListFiltered();
    }

    /// <summary>Selects a row clicked. As in gdu, a click below the rows selects the first.</summary>
    /// <param name="row">The row, or a number past the last.</param>
    public void SelectRow(int row) => Select(row < rows.Count ? row : 0);

    /// <summary>Moves the selection.</summary>
    /// <param name="movement">Where to.</param>
    public void Move(Movement movement) => Select(movement switch
    {
        Movement.Up => SelectedRow - 1,
        Movement.Down => SelectedRow + 1,
        Movement.PageUp => SelectedRow - visibleRows,
        Movement.PageDown => SelectedRow + visibleRows,
        Movement.First => 0,
        Movement.Last => rows.Count - 1,
        _ => SelectedRow,
    });

    /// <summary>Scrolls so that the selected row is among the rows shown, and no more of the space than needed is empty, as tview's table does.</summary>
    /// <param name="height">How many rows fit.</param>
    public void ScrollToSelection(int height)
    {
        height = Math.Max(1, height);
        visibleRows = height;
        int first = Math.Clamp(FirstVisibleRow, Math.Max(0, SelectedRow + 1 - height), SelectedRow);
        FirstVisibleRow = Math.Clamp(first, 0, Math.Max(0, rows.Count - height));
    }

    private void List(DiskItem item)
    {
        ignoredRows.Clear();
        Filters.CloseAll();
        MarkedItems.Clear();
        ListFromTheFirstRow(item);
    }

    private void ListFiltered()
    {
        MarkedItems.Clear();
        Refresh();
        FirstVisibleRow = 0;
        SelectedRow = 0;
    }

    private void Select(int row) => SelectedRow = Math.Clamp(row, 0, Math.Max(0, rows.Count - 1));

    private void Refresh()
    {
        IReadOnlyList<DiskItem> items = order.Sort(Current is DiskDirectory directory ? directory.Children : [], KeyInColumns(), SortOrder);
        List<DiskItem> counted = ListRows(items);
        (long diskUsage, long apparentSize, long itemCount) = TotalsOf(counted, item => item.ItemCount);
        Totals = new ListingTotals(diskUsage, apparentSize, itemCount);
        BarMaxima = BarMaximaOf(items);
    }

    // The bars are parts of all items, those the filters leave out too. gdu knows ignored rows by their index alone,
    // so while a filter is in force it can leave other items out here than it shows as ignored.
    private (long DiskUsage, long ApparentSize, long ItemCount) BarMaximaOf(IReadOnlyList<DiskItem> items)
    {
        List<DiskItem> whole = [.. items.Where((_, index) => !ignoredRows.Contains(FirstItemRow + index))];
        return Columns.ShowRelativeSize ? LargestOf(whole) : TotalsOf(whole, DiskItemOrder.DisplayedItemCount);
    }

    private static (long DiskUsage, long ApparentSize, long ItemCount) TotalsOf(List<DiskItem> items, Func<DiskItem, long> countItems) =>
        (WrappingSum.Of(items, item => item.DiskUsage), WrappingSum.Of(items, item => item.ApparentSize), WrappingSum.Of(items, countItems));

    // Gives the items the totals count: those listed that are not ignored. A collapsed row counts as the start of its chain.
    private List<DiskItem> ListRows(IReadOnlyList<DiskItem> items)
    {
        rows = ListsParentRow ? [new ListingRow(null, IsIgnored: false)] : [];
        List<DiskItem> counted = [];
        if (Current is not null)
        {
            foreach (DiskItem item in items.Where(Filters.LeftIn(Current)))
            {
                bool isIgnored = ignoredRows.Contains(rows.Count);
                rows.Add(RowOf(item, isIgnored));
                if (!isIgnored)
                {
                    counted.Add(item);
                }
            }
        }

        return counted;
    }

    private ListingRow RowOf(DiskItem item, bool isIgnored)
    {
        CollapsedPath? collapsed = CollapsedNameSeparator is char separator ? CollapsedPath.Of(item, separator) : null;
        return new ListingRow(collapsed?.Deepest ?? item, isIgnored) { Collapsed = collapsed };
    }

    // The names are gdu's, in the config file and the footer.
    private static string NameOf(DiskSortKey key) => key switch
    {
        DiskSortKey.Name => "name",
        DiskSortKey.ItemCount => "itemCount",
        DiskSortKey.ModificationTime => "mtime",
        _ => "size",
    };

    // Only size itself follows the sizes shown: a name gdu does not know stays with disk usage.
    private DiskSortKey KeyInColumns() => SortName switch
    {
        "name" => DiskSortKey.Name,
        "itemCount" => DiskSortKey.ItemCount,
        "mtime" => DiskSortKey.ModificationTime,
        "size" when Columns.ShowApparentSize => DiskSortKey.ApparentSize,
        _ => DiskSortKey.Size,
    };

    private static (long DiskUsage, long ApparentSize, long ItemCount) LargestOf(List<DiskItem> items) =>
        (LargestOf(items, item => item.DiskUsage), LargestOf(items, item => item.ApparentSize), LargestOf(items, item => DiskItemOrder.DisplayedItemCount(item)));

    private static long LargestOf(List<DiskItem> items, Func<DiskItem, long> measure) => items.Select(measure).DefaultIfEmpty().Max();
}
