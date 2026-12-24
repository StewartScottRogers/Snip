using Snip.Gdu.Report.Text;
using Snip.Gdu.Tui.Devices;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui;

/// <summary>What the command line, the config files and the machine settle for the terminal UI.</summary>
public sealed record GduTuiOptions
{
    /// <summary>Gets a value indicating whether sizes are apparent sizes at the start (<c>-a</c>).</summary>
    public bool ShowApparentSize { get; init; }

    /// <summary>Gets a value indicating whether bars are relative to the largest item at the start (<c>-B</c>).</summary>
    public bool ShowRelativeSize { get; init; }

    /// <summary>Gets a value indicating whether the item count column is shown at the start (<c>-C</c>).</summary>
    public bool ShowItemCount { get; init; }

    /// <summary>Gets a value indicating whether the modification time column is shown at the start (<c>-M</c>).</summary>
    public bool ShowModificationTime { get; init; }

    /// <summary>Gets a value indicating whether a symbolic link shows <c>name -> target</c> (<c>--show-symlink-target</c>).</summary>
    public bool ShowSymlinkTarget { get; init; }

    /// <summary>Gets a value indicating whether the UI is drawn in gdu's colours, not in black and white (<c>-c</c> turns it off).</summary>
    public bool UseColours { get; init; } = true;

    /// <summary>Gets a value indicating whether size bars are drawn with block characters, not as <c>[###   ]</c> (<c>-u</c> and <c>style.use-old-size-bar</c> turn it off).</summary>
    public bool UseUnicodeBars { get; init; } = true;

    /// <summary>Gets the colours the config file can change (<c>style</c>).</summary>
    public GduTuiColours Colours { get; init; } = new();

    /// <summary>Gets a value indicating whether there is no header, nor the messages shown in it (<c>style.header.hidden</c>).</summary>
    public bool HeaderIsHidden { get; init; }

    /// <summary>Gets a value indicating whether each size bar has its percentage before it (<c>style.show-bar-percentage</c>).</summary>
    public bool ShowBarPercentage { get; init; }

    /// <summary>Gets a value indicating whether the item count column has a bar (<c>style.show-item-count-bar</c>).</summary>
    public bool ShowItemCountBar { get; init; }

    /// <summary>Gets what the listing is sorted by at the start (<c>sorting.by</c>), empty for size.</summary>
    public string SortBy { get; init; } = string.Empty;

    /// <summary>Gets the order at the start (<c>sorting.order</c>): <c>asc</c>, or descending for anything else.</summary>
    public string SortOrder { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether quitting after a scan of 3 seconds or more asks first (<c>--no-confirm-quit</c> turns it off).</summary>
    public bool ConfirmQuit { get; init; } = true;

    /// <summary>Gets a value indicating whether Ctrl+C quits during a scan, not only stops it (<c>--ctrl-c-quits</c>).</summary>
    public bool InterruptQuits { get; init; }

    /// <summary>Gets a value indicating whether deleting, emptying and moving to the trash are off (<c>--no-delete</c>).</summary>
    public bool DeletionIsDisabled { get; init; }

    /// <summary>Gets a value indicating whether they are off because of a time filter, which <c>GDU_ALLOW_DELETE_WITH_FILTER=1</c> overrides.</summary>
    public bool DeletionIsDisabledByTimeFilter { get; init; }

    /// <summary>Gets a value indicating whether items are deleted while the UI goes on (<c>delete-in-background</c> in the config file).</summary>
    public bool DeletesInBackground { get; init; }

    /// <summary>Gets a value indicating whether the items of a directory are deleted in parallel (<c>delete-in-parallel</c> in the config file).</summary>
    public bool DeletesInParallel { get; init; }

    /// <summary>Gets the command that moves an item to the trash (<c>--trash-command</c>), empty for the system's own trash.</summary>
    public string TrashCommand { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether files cannot be viewed (<c>--no-view-file</c>).</summary>
    public bool ViewingIsDisabled { get; init; }

    /// <summary>Gets a value indicating whether no shell is started and no item opened (<c>--no-spawn-shell</c>).</summary>
    public bool LaunchingIsDisabled { get; init; }

    /// <summary>Gets the shell to start (<c>--shell</c>), empty for the environment's.</summary>
    public string Shell { get; init; } = string.Empty;

    /// <summary>Gets a value indicating whether the process moves to each directory listed (<c>change-cwd</c> in the config file).</summary>
    public bool ChangesWorkingDirectory { get; init; }

    /// <summary>Gets a value indicating whether the mouse is used (<c>--mouse</c>).</summary>
    public bool UseMouse { get; init; }

    /// <summary>Gets a value indicating whether a chain of single directories is one row (<c>--collapse-path</c>).</summary>
    public bool CollapsePaths { get; init; }

    /// <summary>Gets a value indicating whether one can go above the scanned root (<c>browse-parent-dirs</c> in the config file).</summary>
    public bool BrowsesAboveRoot { get; init; }

    /// <summary>Gets what gdu's footer ends with under a time filter (<c> Filtered by: time=mtime; since=...</c>), otherwise empty.</summary>
    public string TimeFilterText { get; init; } = string.Empty;

    /// <summary>Gets what makes a new scan of the absolute paths it is given, with the options and filters of the first one.</summary>
    public Func<IReadOnlyList<string>, ScanTreeLoad> NewScan { get; init; } = _ => throw new InvalidOperationException("No way to scan was given.");

    /// <summary>Gets where the disk screen gets its disks and their scans (<c>--show-disks</c>), or <see langword="null"/> when there is no such screen.</summary>
    public TuiDisks? Disks { get; init; }

    /// <summary>Gets the database that keeps the scans (<c>--db</c>), or <see langword="null"/>.</summary>
    public TuiDatabase? Database { get; init; }

    /// <summary>Gets how sizes are written: <c>--si</c> or <c>BLOCK_SIZE</c>.</summary>
    public TextListingOptions SizeText { get; init; } = new();

    /// <summary>Gets the separator between the names of a path.</summary>
    public char DirectorySeparator { get; init; } = '/';

    /// <summary>Gets the time zone modification times are shown in.</summary>
    public TimeZoneInfo TimeZone { get; init; } = TimeZoneInfo.Utc;
}
