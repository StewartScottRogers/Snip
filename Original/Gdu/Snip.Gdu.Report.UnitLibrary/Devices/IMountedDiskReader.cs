namespace Snip.Gdu.Report.Devices;

/// <summary>Finds the disks gdu's <c>--show-disks</c> lists on one platform.</summary>
public interface IMountedDiskReader
{
    /// <summary>Reads the mounted disks and their capacities.</summary>
    /// <param name="cancellationToken">Stops waiting for a mount that does not answer.</param>
    /// <returns>The disks, or gdu's error.</returns>
    MountedDiskList Read(CancellationToken cancellationToken);
}
