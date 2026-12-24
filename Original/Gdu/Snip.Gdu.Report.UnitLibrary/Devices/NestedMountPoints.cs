using Snip.Gdu.Scanner;

namespace Snip.Gdu.Report.Devices;

/// <summary>Finds the other file systems mounted below a disk's mount point, as gdu's <c>GetNestedMountpointsPaths</c>.</summary>
internal static class NestedMountPoints
{
    /// <summary>Finds the mounts below a mount point that are not known to be the same file system, such as a directory of it bound to another place.</summary>
    /// <param name="mountPoint">The disk's mount point, which holds no symbolic link: the system names it so.</param>
    /// <param name="mounts">The mounts.</param>
    /// <param name="fileSystemNumber">The number of the file system mounted there, or <see langword="null"/> when it is not known.</param>
    /// <returns>Their mount points.</returns>
    public static IReadOnlyList<string> Below(string mountPoint, IEnumerable<MountEntry> mounts, ulong? fileSystemNumber) =>
    [
        .. mounts
            .Where(mount => ScanRoots.IsNested(mount.MountPoint, mountPoint, '/'))
            .Where(mount => fileSystemNumber is null || mount.FileSystemNumber != fileSystemNumber)
            .Select(mount => mount.MountPoint),
    ];
}
