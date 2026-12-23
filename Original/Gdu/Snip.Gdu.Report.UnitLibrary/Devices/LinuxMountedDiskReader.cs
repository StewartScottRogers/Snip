using Snip.Gdu.Scanner.Filters;

namespace Snip.Gdu.Report.Devices;

/// <summary>Finds Linux's disks as gdu does: the mounts of <c>/proc/self/mountinfo</c> that are devices, ZFS or NFS, but no snap package.</summary>
/// <param name="readText">Reads a file's text.</param>
/// <param name="readCapacity">Reads the capacity of the file system mounted on a directory.</param>
public sealed class LinuxMountedDiskReader(Func<string, string> readText, Func<string, DiskCapacityReading> readCapacity) : IMountedDiskReader
{
    /// <summary>The mount table gdu reads.</summary>
    public const string MountTablePath = "/proc/self/mountinfo";

    /// <inheritdoc/>
    public MountedDiskList Read(CancellationToken cancellationToken)
    {
        string table;
        try
        {
            table = readText(MountTablePath);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return new MountedDiskList([], IgnoreFileLines.OpenFailure(MountTablePath, failure, windows: false));
        }

        return MountedDiskList.Measure(LinuxMountTable.Parse(table).Where(IsListed), readCapacity, cancellationToken);
    }

    private static bool IsListed(MountEntry mount) =>
        !mount.MountPoint.Contains("/snap/", StringComparison.Ordinal)
        && (mount.Device.StartsWith("/dev", StringComparison.Ordinal) || mount.FileSystemType is "zfs" or "nfs" or "nfs4");
}
