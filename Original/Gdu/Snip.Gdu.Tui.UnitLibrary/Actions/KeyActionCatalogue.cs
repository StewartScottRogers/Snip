using Snip.Gdu.Analysis;
using Snip.Gdu.Tui.Actions.Deletion;
using Snip.Gdu.Tui.Actions.Filtering;
using Snip.Gdu.Tui.Actions.ItemInfo;
using Snip.Gdu.Tui.Actions.Launching;
using Snip.Gdu.Tui.Actions.Marking;
using Snip.Gdu.Tui.Actions.Trash;
using Snip.Gdu.Tui.Actions.Viewing;
using Snip.Gdu.Tui.Listing;

namespace Snip.Gdu.Tui.Actions;

/// <summary>
/// The keys with an action of their own. A key the help names (<see cref="HelpLines"/>) that is not here answers that
/// it is not yet ported, so porting one is a class beside this and one line below. Two entries are not characters typed:
/// <c>'\t'</c> runs for Tab during a scan, and <c>'\u001a'</c> for Ctrl+Z whatever is shown.
/// </summary>
internal static class KeyActionCatalogue
{
    // One order-free line per key: the file is merge=union, so tasks may add lines at once.
    private static readonly Dictionary<char, IKeyAction> Actions = new()
    {
        ['a'] = new ChangeColumnsAction(columns => columns with { ShowApparentSize = !columns.ShowApparentSize }),
        ['B'] = new ChangeColumnsAction(columns => columns with { ShowRelativeSize = !columns.ShowRelativeSize }),
        ['c'] = new ChangeColumnsAction(columns => columns with { ShowItemCount = !columns.ShowItemCount }),
        ['m'] = new ChangeColumnsAction(columns => columns with { ShowModificationTime = !columns.ShowModificationTime }),
        ['n'] = new SortAction(DiskSortKey.Name),
        ['s'] = new SortAction(DiskSortKey.Size),
        ['C'] = new SortAction(DiskSortKey.ItemCount),
        ['M'] = new SortAction(DiskSortKey.ModificationTime),
        ['I'] = new IgnoreAction(),
        ['r'] = new RescanAction(),
        ['/'] = new FilterAction(ListingFilterKind.Name),
        ['T'] = new FilterAction(ListingFilterKind.Type),
        ['d'] = new DeletionAction(DeletionMode.Delete, DeletionFiles.ForThisMachine()),
        ['D'] = new DeletionAction(DeletionMode.Trash, DeletionFiles.ForThisMachine(), TrashChoice.ForThisMachine().For),
        ['e'] = new DeletionAction(DeletionMode.Empty, DeletionFiles.ForThisMachine()),
        [' '] = new MarkAction(),
        ['p'] = new PrintMarkedAction(),
        ['y'] = new CopyPathAction(OperatingSystem.IsMacOS()),
        ['b'] = new SpawnShellAction(),
        ['o'] = new OpenItemAction(OpenItemAction.OpenerFor(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS())),
        ['\u001a'] = new SuspendAction(new PosixJobControl()),
        ['v'] = new ViewFileAction(ViewedFiles.ForThisMachine()),
        ['i'] = new ItemInfoAction(),
        ['E'] = new Export.ExportAction(new Export.ExportFiles(OperatingSystem.IsWindows())),
        ['\t'] = new Loading.ScanPreviewAction(),
    };

    /// <summary>The action of a key, or <see langword="null"/>.</summary>
    /// <param name="key">The character typed.</param>
    public static IKeyAction? Find(char key) => Actions.GetValueOrDefault(key);
}
