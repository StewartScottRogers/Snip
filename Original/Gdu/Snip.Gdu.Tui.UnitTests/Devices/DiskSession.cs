using Snip.Gdu.Report.Devices;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Loading;

namespace Snip.Gdu.Tui.Devices;

/// <summary>The UI of <c>--show-disks</c> over a <see cref="FakeMountedDiskReader"/>, whose disks are scanned on a <see cref="FixtureTree"/>.</summary>
internal sealed class DiskSession
{
    public DiskSession(IReadOnlyList<MountedDisk>? disks = null, GduTuiOptions? options = null)
    {
        Reader.Disks = disks ?? FakeMountedDiskReader.Measured;
        TuiDisks source = new(Reader.Read, (disk, listed) =>
        {
            Chosen.Add(disk.MountPoint);
            CollectionAssert.AreEqual(Reader.Disks.ToList(), listed.OrderBy(Reader.Disks.ToList().IndexOf).ToList());
            return FailsToScan
                ? paths => new ScanTreeLoad(filter => Tree.ScanWith(filter, "/work/gone"), IncludeEverythingScanFilter.Instance, paths)
                : Tree.NewScans(IncludeEverythingScanFilter.Instance);
        })
        {
            WriteError = text => TerminalProgress.Add(text),
        };
        Driver = new SessionDriver((options ?? new GduTuiOptions()) with { Disks = source });
        Driver.Session.Disks!.Open(Reader.Read(CancellationToken.None).Disks);
    }

    /// <summary>Gets disks at the two directories of the tree that can be scanned, the larger first.</summary>
    public static MountedDisk[] Scannable =>
    [
        FakeMountedDiskReader.Disk("/dev/first", "/work/t", 100000, 90000),
        FakeMountedDiskReader.Disk("/dev/second", "/work/u", 100000, 10),
    ];

    public FakeMountedDiskReader Reader { get; } = new();

    public FixtureTree Tree { get; } = new();

    public SessionDriver Driver { get; }

    /// <summary>Whether every scan ends with an error and no tree.</summary>
    public bool FailsToScan { get; init; }

    /// <summary>The mount points of the disks chosen.</summary>
    public List<string> Chosen { get; } = [];

    /// <summary>What was written to standard error.</summary>
    public List<string> TerminalProgress { get; } = [];

    public string PathRow => Driver.Rows()[1];

    /// <summary>The device names listed, in order.</summary>
    public string[] Devices => [.. Driver.Session.Disks!.Disks.Disks.Select(disk => disk.Device)];
}
