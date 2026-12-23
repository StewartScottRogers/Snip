namespace Snip.Gdu.Report.Devices;

/// <summary>The disks gdu's <c>--show-disks</c> lists, or why it lists none.</summary>
/// <param name="Disks">The disks in the system's order; empty when there is an error.</param>
/// <param name="Error">gdu's text after <c>loading mount points: </c>, or <see langword="null"/>.</param>
public sealed record MountedDiskList(IReadOnlyList<MountedDisk> Disks, string? Error)
{
    /// <summary>
    /// Asks for each mount's capacity in turn, stopping at the first the system refuses, as gdu does. A network mount that
    /// does not answer holds the listing up, as it holds gdu up; each question runs on a thread of its own, so that
    /// cancelling still returns.
    /// </summary>
    /// <param name="mounts">The mounts to list.</param>
    /// <param name="readCapacity">Reads the capacity of the file system mounted on a directory.</param>
    /// <param name="cancellationToken">Stops waiting for an answer.</param>
    /// <returns>The list.</returns>
    internal static MountedDiskList Measure(
        IEnumerable<MountEntry> mounts, Func<string, DiskCapacityReading> readCapacity, CancellationToken cancellationToken)
    {
        List<MountedDisk> disks = [];
        foreach (MountEntry mount in mounts)
        {
            // The caller is synchronous (ISnipCommand.Run) and the task awaits nothing, so waiting here cannot deadlock.
            DiskCapacityReading reading = Task.Factory
                .StartNew(() => readCapacity(mount.MountPoint), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)
                .WaitAsync(cancellationToken)
                .GetAwaiter()
                .GetResult();
            if (reading.Error is not null)
            {
                return new MountedDiskList([], reading.Error);
            }

            disks.Add(new MountedDisk(mount.Device, mount.MountPoint, reading.Capacity));
        }

        return new MountedDiskList(disks, null);
    }
}
