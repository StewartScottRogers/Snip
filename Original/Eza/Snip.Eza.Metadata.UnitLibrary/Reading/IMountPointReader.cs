namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads the file systems mounted now.</summary>
public interface IMountPointReader
{
    /// <summary>Reads the mounts, in the order they were made.</summary>
    /// <returns>The mounts; none on Windows, where eza shows none.</returns>
    IReadOnlyList<MountPoint> Read();
}
