namespace Snip.Gdu.Report.Devices;

/// <summary>Finds macOS's disks as gdu does: the mounts that are devices or ZFS.</summary>
/// <param name="readMounts">Reads the system's mounts, without asking any of them.</param>
/// <param name="readCapacity">Reads the capacity of the file system mounted on a directory.</param>
public sealed class MacOsMountedDiskReader(Func<IReadOnlyList<MountEntry>> readMounts, Func<string, DiskCapacityReading> readCapacity) : IMountedDiskReader
{
    /// <inheritdoc/>
    public MountedDiskList Read(CancellationToken cancellationToken) =>
        MountedDiskList.Measure(readMounts().Where(IsListed), readCapacity, cancellationToken);

    private static bool IsListed(MountEntry mount) =>
        mount.Device.StartsWith("/dev", StringComparison.Ordinal) || mount.FileSystemType == "zfs";
}
