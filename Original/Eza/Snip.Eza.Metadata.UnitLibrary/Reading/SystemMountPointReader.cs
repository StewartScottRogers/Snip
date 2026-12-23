using System.Diagnostics.CodeAnalysis;

namespace Snip.Eza.Metadata.Reading;

/// <summary>Reads the running system's mounts: <c>/proc/self/mounts</c> on Linux, <c>getfsstat</c> on macOS, none on Windows.</summary>
[ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
public sealed class SystemMountPointReader : IMountPointReader
{
    /// <inheritdoc/>
    public IReadOnlyList<MountPoint> Read() => OperatingSystem.IsWindows() ? [] : ReadOnUnix();

    private static IReadOnlyList<MountPoint> ReadOnUnix()
    {
        if (OperatingSystem.IsMacOS())
        {
            return MacOsMountPoints.Read();
        }

        try
        {
            return LinuxMountTable.Parse(File.ReadAllText("/proc/self/mounts"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
