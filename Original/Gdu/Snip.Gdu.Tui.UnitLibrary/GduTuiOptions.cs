using Snip.Gdu.Report.Text;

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

    /// <summary>Gets a value indicating whether size bars are drawn with block characters, not as <c>[###   ]</c> (<c>-u</c> turns it off).</summary>
    public bool UseUnicodeBars { get; init; } = true;

    /// <summary>Gets a value indicating whether quitting after a scan of 3 seconds or more asks first (<c>--no-confirm-quit</c> turns it off).</summary>
    public bool ConfirmQuit { get; init; } = true;

    /// <summary>Gets a value indicating whether Ctrl+C quits during a scan, not only stops it (<c>--ctrl-c-quits</c>).</summary>
    public bool InterruptQuits { get; init; }

    /// <summary>Gets how sizes are written: <c>--si</c> or <c>BLOCK_SIZE</c>.</summary>
    public TextListingOptions SizeText { get; init; } = new();

    /// <summary>Gets the separator between the names of a path.</summary>
    public char DirectorySeparator { get; init; } = '/';

    /// <summary>Gets the time zone modification times are shown in.</summary>
    public TimeZoneInfo TimeZone { get; init; } = TimeZoneInfo.Utc;
}
