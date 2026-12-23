namespace Snip.Gdu.Report.Devices;

/// <summary>One line of the system's mount table.</summary>
/// <param name="Device">What is mounted, as the system names it.</param>
/// <param name="MountPoint">The directory it is mounted on.</param>
/// <param name="FileSystemType">The file system's type.</param>
public sealed record MountEntry(string Device, string MountPoint, string FileSystemType);
