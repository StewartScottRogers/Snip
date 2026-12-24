namespace Snip.Gdu.Report.Devices;

/// <summary>One line of the system's mount table.</summary>
/// <param name="Device">What is mounted, as the system names it.</param>
/// <param name="MountPoint">The directory it is mounted on.</param>
/// <param name="FileSystemType">The file system's type.</param>
public sealed record MountEntry(string Device, string MountPoint, string FileSystemType)
{
    /// <summary>Gets the number of the file system, which the files on it have as their device, or <see langword="null"/> where the table does not say.</summary>
    public ulong? FileSystemNumber { get; init; }
}
