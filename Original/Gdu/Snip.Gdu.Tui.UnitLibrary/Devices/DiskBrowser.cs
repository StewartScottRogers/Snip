using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Input;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Devices;

/// <summary>
/// Which disks are listed, in what order, and which row is selected. Row 0 is the heading, which scrolls with the disks as in gdu and is
/// never selected. A row stands for a disk and for no item on it, so nothing that deletes can be given one.
/// </summary>
internal sealed class DiskBrowser
{
    private const int FirstDiskRow = 1;

    private int visibleRows;

    /// <summary>Gets the disks, in the order of their rows.</summary>
    public IReadOnlyList<MountedDisk> Disks { get; private set; } = [];

    /// <summary>Gets what the footer says they are sorted by: the order when they were listed, not one chosen since that sorts no disks.</summary>
    public (string Name, DiskSortOrder Order) Sorting { get; private set; }

    /// <summary>Gets the selected row, that of the first disk where there is none.</summary>
    public int SelectedRow { get; private set; } = FirstDiskRow;

    /// <summary>Gets the first row shown.</summary>
    public int FirstVisibleRow { get; private set; }

    /// <summary>Gets the selected disk, or <see langword="null"/> when there is none.</summary>
    public MountedDisk? SelectedDisk => SelectedRow <= Disks.Count ? Disks[SelectedRow - FirstDiskRow] : null;

    /// <summary>Lists disks, sorted by gdu's name for used size or device name; any other name leaves them in the order given.</summary>
    /// <param name="disks">The disks.</param>
    /// <param name="name">The name of what to sort by.</param>
    /// <param name="order">Which way.</param>
    /// <param name="mountPoint">The mount point of the disk to select, the first with it; the first of all when none has it.</param>
    public void List(IReadOnlyList<MountedDisk> disks, string name, DiskSortOrder order, string? mountPoint)
    {
        Comparer<MountedDisk> comparer = Comparer<MountedDisk>.Create(ComparisonBy(name));

        // Both keep the order of disks that tie, as Go's sort does for up to twelve.
        Disks = [.. order == DiskSortOrder.Ascending ? disks.OrderBy(disk => disk, comparer) : disks.OrderByDescending(disk => disk, comparer)];
        Sorting = (name, order);
        SelectedRow = Math.Max(0, Disks.ToList().FindIndex(disk => disk.MountPoint == mountPoint)) + FirstDiskRow;
    }

    private static Comparison<MountedDisk> ComparisonBy(string name) => name switch
    {
        "size" => (first, second) => first.Capacity.Used.CompareTo(second.Capacity.Used),
        "name" => (first, second) => PathBytes.Compare(first.Device, second.Device),
        _ => (_, _) => 0,
    };

    /// <summary>Shows the rows from the top again.</summary>
    public void ScrollToTop() => FirstVisibleRow = 0;

    /// <summary>Selects a row clicked. As in gdu, a click on the heading or below the disks selects the first disk.</summary>
    /// <param name="row">The row, the heading being 0, or a number past the last.</param>
    public void SelectRow(int row) => SelectedRow = row >= FirstDiskRow && row <= Disks.Count ? row : FirstDiskRow;

    /// <summary>Moves the selection.</summary>
    /// <param name="movement">Where to.</param>
    public void Move(Movement movement)
    {
        int row = movement switch
        {
            Movement.Up => SelectedRow - 1,
            Movement.Down => SelectedRow + 1,
            Movement.PageUp => SelectedRow - visibleRows,
            Movement.PageDown => SelectedRow + visibleRows,
            Movement.First => FirstDiskRow,
            Movement.Last => Disks.Count,
            _ => SelectedRow,
        };
        SelectedRow = Math.Clamp(row, FirstDiskRow, Math.Max(FirstDiskRow, Disks.Count));
    }

    /// <summary>Scrolls as little as shows the selected row, and leaves no space empty that a row could fill.</summary>
    /// <param name="height">How many rows fit.</param>
    public void ScrollToSelection(int height)
    {
        height = Math.Max(1, height);
        visibleRows = height;
        int first = Math.Clamp(FirstVisibleRow, Math.Max(0, SelectedRow + 1 - height), SelectedRow);
        FirstVisibleRow = Math.Clamp(first, 0, Math.Max(0, Disks.Count + FirstDiskRow - height));
    }
}
