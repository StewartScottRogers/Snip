using Snip.Gdu.Report.Devices;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Devices;

/// <summary>What the disk screen of <c>--show-disks</c> needs of the machine and the command line.</summary>
/// <param name="Read">Reads the disks again. It may wait for one that does not answer, until its argument is cancelled.</param>
/// <param name="NewScansOf">
/// Gives what makes the scans of the disk it is given and of the directories on it, as <see cref="GduTuiOptions.NewScan"/> does, without the other
/// file systems mounted below it. Its second argument is every disk listed.
/// </param>
public sealed record TuiDisks(
    Func<CancellationToken, MountedDiskList> Read,
    Func<MountedDisk, IReadOnlyList<MountedDisk>, Func<IReadOnlyList<string>, ScanTreeLoad>> NewScansOf)
{
    /// <summary>Gets a value indicating whether the scan of a chosen disk shows how much of its size was found (<c>style.progress-modal.show-disk-progress-bar</c>).</summary>
    public bool ShowsProgressBar { get; init; } = true;

    /// <summary>Gets what writes to standard error, where gdu tells the terminal itself how far that scan is.</summary>
    public Action<string> WriteError { get; init; } = _ => { };
}
