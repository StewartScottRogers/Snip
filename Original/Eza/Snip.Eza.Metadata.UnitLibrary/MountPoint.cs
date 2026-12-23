namespace Snip.Eza.Metadata;

/// <summary>One mounted file system, as <c>-M</c>/<c>--mounts</c> shows it.</summary>
/// <param name="Path">The full path it is mounted on; a file when a single file is mounted.</param>
/// <param name="Source">What is mounted: a device, or the name given to the mount.</param>
/// <param name="FileSystemType">The file system's type, such as <c>ext4</c>.</param>
public sealed record MountPoint(string Path, string Source, string FileSystemType);
