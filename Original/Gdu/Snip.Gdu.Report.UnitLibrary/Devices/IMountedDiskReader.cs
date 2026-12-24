namespace Snip.Gdu.Report.Devices;

/// <summary>Finds the disks gdu's <c>--show-disks</c> lists on one platform.</summary>
public interface IMountedDiskReader
{
    /// <summary>Reads the mounted disks and their capacities.</summary>
    /// <param name="cancellationToken">Stops waiting for a mount that does not answer.</param>
    /// <returns>The disks, or gdu's error.</returns>
    MountedDiskList Read(CancellationToken cancellationToken);

    /// <summary>
    /// Finds what a scan of one disk leaves out, as in gdu: every other file system mounted below it, whether it is a listed disk or not.
    /// It asks none of them anything.
    /// </summary>
    /// <param name="mountPoint">The disk's mount point.</param>
    /// <param name="listed">The disks listed with it, which stand in for the system's mounts when those cannot be read.</param>
    /// <param name="numberOf">Tells the number of the file system a path is on, or <see langword="null"/>.</param>
    /// <returns>The absolute paths they are mounted on.</returns>
    IReadOnlyList<string> OtherMountPointsBelow(string mountPoint, IReadOnlyList<MountedDisk> listed, Func<string, ulong?> numberOf);
}
