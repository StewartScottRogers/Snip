using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Gdu.Report.Devices;

/// <summary>Asks the C library about mounts: <c>statfs</c> on Linux (glibc) and macOS, and macOS's <c>getfsstat</c>.</summary>
// Not measured: coverage is measured on Windows only, where this cannot run. What it fills is decoded by DiskCapacity
// and MacOsMountList, which are unit tested on every system.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class LibcMounts
{
    private const string LinuxLibrary = "libc.so.6";
    private const string MacLibrary = "/usr/lib/libSystem.B.dylib";
    private const int DoNotWait = 2;

    // Room for mounts made between counting them and reading them.
    private const int SpareEntries = 8;

    /// <summary>Reads a file system's capacity on Linux.</summary>
    /// <param name="mountPoint">The directory it is mounted on.</param>
    /// <returns>The capacity, or the system's reason.</returns>
    public static DiskCapacityReading ReadLinuxCapacity(string mountPoint)
    {
        byte[] buffer = new byte[DiskCapacity.StatFsBufferLength];
        return LinuxStatFs(NullTerminatedUtf8(mountPoint), buffer) == 0
            ? new DiskCapacityReading(DiskCapacity.FromLinuxStatFs(buffer), null)
            : new DiskCapacityReading(default, LastErrorAsGoWordsIt());
    }

    /// <summary>Reads a file system's capacity on macOS.</summary>
    /// <param name="mountPoint">The directory it is mounted on.</param>
    /// <returns>The capacity, or the system's reason.</returns>
    public static DiskCapacityReading ReadMacOsCapacity(string mountPoint)
    {
        byte[] path = NullTerminatedUtf8(mountPoint);
        byte[] buffer = new byte[DiskCapacity.StatFsBufferLength];
        int result = IsIntel ? MacStatFsInode64(path, buffer) : MacStatFs(path, buffer);
        return result == 0
            ? new DiskCapacityReading(DiskCapacity.FromMacOsStatFs(buffer), null)
            : new DiskCapacityReading(default, LastErrorAsGoWordsIt());
    }

    /// <summary>Reads macOS's mounts from what the system already knows, waiting for none of them.</summary>
    /// <returns>The mounts in the system's order; none when it refuses.</returns>
    public static IReadOnlyList<MountEntry> ReadMacOsMounts()
    {
        int count = GetMacMounts(null, 0);
        byte[] buffer = new byte[(Math.Max(count, 0) + SpareEntries) * MacOsMountList.EntryLength];
        int filled = GetMacMounts(buffer, buffer.Length);
        return MacOsMountList.Decode(buffer.AsSpan(0, Math.Max(filled, 0) * MacOsMountList.EntryLength));
    }

    private static bool IsIntel => RuntimeInformation.ProcessArchitecture == Architecture.X64;

    private static int GetMacMounts(byte[]? buffer, int length) =>
        IsIntel ? MacGetFsStatInode64(buffer, length, DoNotWait) : MacGetFsStat(buffer, length, DoNotWait);

    // Go's texts are the C library's without the capital: "permission denied".
    private static string LastErrorAsGoWordsIt()
    {
        string text = Marshal.GetLastPInvokeErrorMessage();
        return char.ToLowerInvariant(text[0]) + text[1..];
    }

    private static byte[] NullTerminatedUtf8(string path)
    {
        byte[] bytes = new byte[Encoding.UTF8.GetByteCount(path) + 1];
        Encoding.UTF8.GetBytes(path, bytes);
        return bytes;
    }

    [DllImport(LinuxLibrary, EntryPoint = "statfs", SetLastError = true)]
    private static extern int LinuxStatFs(byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "statfs", SetLastError = true)]
    private static extern int MacStatFs(byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "statfs$INODE64", SetLastError = true)]
    private static extern int MacStatFsInode64(byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "getfsstat")]
    private static extern int MacGetFsStat([Out] byte[]? buffer, int length, int flags);

    [DllImport(MacLibrary, EntryPoint = "getfsstat$INODE64")]
    private static extern int MacGetFsStatInode64([Out] byte[]? buffer, int length, int flags);
}
