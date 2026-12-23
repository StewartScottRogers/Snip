namespace Snip.Gdu.Report.Devices;

/// <summary>One disk of gdu's <c>--show-disks</c>.</summary>
/// <param name="Device">What is mounted, as the system names it.</param>
/// <param name="MountPoint">The directory it is mounted on.</param>
/// <param name="Capacity">Its size and free space.</param>
public sealed record MountedDisk(string Device, string MountPoint, DiskCapacity Capacity);
