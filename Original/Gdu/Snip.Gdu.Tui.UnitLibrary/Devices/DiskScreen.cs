using Snip.Gdu.Analysis;
using Snip.Gdu.Report.Devices;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Devices;

/// <summary>
/// The screen of <c>--show-disks</c>: choosing a disk scans it, and going up from the top of that scan comes back. Coming back drops the scan
/// with its marks, so that no key reaches a disk that is not shown (ADR-0356).
/// </summary>
/// <param name="session">The UI.</param>
/// <param name="source">Where the disks come from.</param>
internal sealed class DiskScreen(TuiSession session, TuiDisks source)
{
    private readonly CancellationTokenSource reading = new();

    /// <summary>Gets the disks listed.</summary>
    public DiskBrowser Disks { get; } = new();

    /// <summary>Gets a value indicating whether the disks are shown, not the scan of one.</summary>
    public bool IsShown => session.Browser.Current is null;

    /// <summary>Gets the path of the disk scanned last, which gdu still shows above the disks and prints for Q; empty before the first scan.</summary>
    public string LastPath { get; private set; } = string.Empty;

    /// <summary>Shows the disks for the first time.</summary>
    /// <param name="disks">The disks.</param>
    public void Open(IReadOnlyList<MountedDisk> disks)
    {
        session.DoAtTheEnd(reading.Cancel);
        List(disks);
    }

    /// <summary>Acts on a key of the listing.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key was for the disks.</returns>
    public bool Press(KeyPress key) => ArrowOf(key) switch
    {
        KeyKind.Left => LeaveDisk(),
        KeyKind.Enter => PressEnter(),
        KeyKind.Right => IsShown && PressEnter(),
        _ => IsShown && Move(MovementKeys.Of(key)),
    };

    /// <summary>Sorts the disks shown by the order just chosen, when it is one gdu has for disks.</summary>
    /// <param name="key">What was asked for.</param>
    public void SortBy(DiskSortKey key)
    {
        if (IsShown && key is DiskSortKey.Size or DiskSortKey.Name)
        {
            List(Disks.Disks);
        }
    }

    private static KeyKind ArrowOf(KeyPress key) => key.Character switch
    {
        'h' => KeyKind.Left,
        'l' => KeyKind.Right,
        _ => key.Kind,
    };

    // As in gdu, whose table keeps the disks' own answer to Enter: in the scan of a disk it opens nothing, and only the right arrow does.
    private bool PressEnter()
    {
        if (IsShown && Disks.SelectedDisk is MountedDisk disk)
        {
            Scan(disk);
        }

        return true;
    }

    private bool Move(Movement movement)
    {
        Disks.Move(movement);
        return movement != Movement.None;
    }

    private bool LeaveDisk()
    {
        if (!IsShown && !session.Browser.IsAtTop)
        {
            return false;
        }

        DiskReadingPage page = new();
        session.OpenPage(page);
        session.RunBeside(() => source.Read(reading.Token), mounted =>
        {
            session.ClosePage(page);
            ShowAgain(mounted);
        });
        return true;
    }

    // On an error what was shown stays, and the key can be tried again; gdu shows the same but then answers no key.
    private void ShowAgain(MountedDiskList mounted)
    {
        if (mounted.Error is not null)
        {
            session.ShowError("Error listing devices: " + mounted.Error);
            return;
        }

        if (!IsShown)
        {
            LastPath = session.Browser.CurrentPath;
            session.Browser.Leave();
            Disks.ScrollToTop();
        }

        List(mounted.Disks);
    }

    private void List(IReadOnlyList<MountedDisk> disks) => Disks.List(disks, session.Browser.SortName, session.Browser.SortOrder, LastPath);

    private void Scan(MountedDisk disk)
    {
        session.NewScan = source.NewScansOf(disk, Disks.Disks);
        session.Browser.StartSortedBy(session.Options.SortBy, session.Options.SortOrder);
        ScanTreeLoad scan = session.NewScan([disk.MountPoint]);
        DiskScanProgress? progress = source.ShowsProgressBar && disk.Capacity.Size > 0
            ? new DiskScanProgress(session.Theme, scan, disk.Capacity.Size, source.WriteError)
            : null;
        session.Scan(scan, session.ListDisk, progress);
    }
}
