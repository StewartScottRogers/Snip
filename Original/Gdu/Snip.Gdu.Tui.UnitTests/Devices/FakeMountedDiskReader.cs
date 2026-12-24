using Snip.Gdu.Report.Devices;

namespace Snip.Gdu.Tui.Devices;

/// <summary>Made-up disks, or an error in place of them.</summary>
internal sealed class FakeMountedDiskReader : IMountedDiskReader
{
    /// <summary>The disks gdu 6.0.0 listed in the container these tests' screens were measured in.</summary>
    public static readonly MountedDisk[] Measured =
    [
        Disk("/dev/made-up1", "/m/one", 10485760, 3596288),
        Disk("/dev/zebra", "/m/two", 1048576, 208896),
        Disk("/dev/apple", "/m/with space", 102400, 102400),
        Disk("/dev/nothing", "/m/unlimited", 0, 0),
        Disk("/dev/inner", "/m/one/inner", 1048576, 61440),
    ];

    public IReadOnlyList<MountedDisk> Disks { get; set; } = Measured;

    public string? Error { get; set; }

    /// <summary>How often the disks were read.</summary>
    public int Readings { get; private set; }

    /// <summary>What stops the last reading.</summary>
    public CancellationToken Cancellation { get; private set; }

    public static MountedDisk Disk(string device, string mountPoint, long size, long used) => new(device, mountPoint, new DiskCapacity(size, size - used));

    public MountedDiskList Read(CancellationToken cancellationToken)
    {
        Readings++;
        Cancellation = cancellationToken;
        return new MountedDiskList(Error is null ? Disks : [], Error);
    }

    public IReadOnlyList<string> OtherMountPointsBelow(string mountPoint, IReadOnlyList<MountedDisk> listed, Func<string, ulong?> numberOf) => [];
}
