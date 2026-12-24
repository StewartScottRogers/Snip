namespace Snip.Gdu.Report.Devices;

/// <summary>Finds macOS's disks as gdu does: the mounts that are devices or ZFS.</summary>
/// <param name="readMounts">Reads the system's mounts, without asking any of them.</param>
/// <param name="readCapacity">Reads the capacity of the file system mounted on a directory.</param>
public sealed class MacOsMountedDiskReader(Func<IReadOnlyList<MountEntry>> readMounts, Func<string, DiskCapacityReading> readCapacity) : IMountedDiskReader
{
    // Where macOS mounts the APFS Data volume. Directories such as /Volumes are reached both from / and from below it.
    private const string DataVolume = "/System/Volumes/Data";

    /// <inheritdoc/>
    public MountedDiskList Read(CancellationToken cancellationToken) =>
        MountedDiskList.Measure(readMounts().Where(IsListed), readCapacity, cancellationToken);

    /// <inheritdoc/>
    public IReadOnlyList<string> OtherMountPointsBelow(string mountPoint, IReadOnlyList<MountedDisk> listed, Func<string, ulong?> numberOf) =>
        NestedMountPoints.Below(mountPoint, readMounts().Select(mount => SeenFrom(mountPoint, mount)), fileSystemNumber: null);

    private static bool IsListed(MountEntry mount) =>
        mount.Device.StartsWith("/dev", StringComparison.Ordinal) || mount.FileSystemType == "zfs";

    private static MountEntry SeenFrom(string mountPoint, MountEntry mount) =>
        IsAtOrBelowDataVolume(mountPoint) && !IsAtOrBelowDataVolume(mount.MountPoint) && mount.MountPoint != "/"
            ? mount with { MountPoint = DataVolume + mount.MountPoint }
            : mount;

    private static bool IsAtOrBelowDataVolume(string path) => (path + "/").StartsWith(DataVolume + "/", StringComparison.Ordinal);
}
