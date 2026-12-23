namespace Snip.Gdu.Report.Devices;

/// <summary>Chooses what reads a platform's mounted disks.</summary>
public static class SystemMountedDisks
{
    /// <summary>Gets the reader for the machine this process runs on.</summary>
    public static IMountedDiskReader ForThisMachine() => For(OperatingSystem.IsLinux(), OperatingSystem.IsMacOS());

    /// <summary>Chooses the reader for a platform.</summary>
    /// <param name="linux">Whether the system is Linux.</param>
    /// <param name="macOS">Whether the system is macOS.</param>
    /// <returns>The reader; elsewhere, one that answers as gdu does on Windows.</returns>
    internal static IMountedDiskReader For(bool linux, bool macOS)
    {
        if (linux)
        {
            return ForLinux();
        }

        return macOS ? ForMacOs() : new UnsupportedMountedDiskReader();
    }

    private static LinuxMountedDiskReader ForLinux() => new(File.ReadAllText, LibcMounts.ReadLinuxCapacity);

    private static MacOsMountedDiskReader ForMacOs() => new(LibcMounts.ReadMacOsMounts, LibcMounts.ReadMacOsCapacity);
}
