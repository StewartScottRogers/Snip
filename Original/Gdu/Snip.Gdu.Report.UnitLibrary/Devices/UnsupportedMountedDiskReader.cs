namespace Snip.Gdu.Report.Devices;

/// <summary>Answers as gdu does on Windows, where it lists no disks.</summary>
public sealed class UnsupportedMountedDiskReader : IMountedDiskReader
{
    /// <inheritdoc/>
    public MountedDiskList Read(CancellationToken cancellationToken) =>
        new([], "Only Linux platform is supported for listing devices");

    /// <inheritdoc/>
    public IReadOnlyList<string> OtherMountPointsBelow(string mountPoint, IReadOnlyList<MountedDisk> listed, Func<string, ulong?> numberOf) => [];
}
