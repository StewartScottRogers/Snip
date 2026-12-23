using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads macOS's mounts with <c>getfsstat</c>. Its <c>struct statfs</c> (64-bit inodes) is 2,168 bytes, holding the type's
/// name at 72, the path mounted on at 88 and the source at 1,112, each ending in a null byte.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on macOS; coverage is measured on Windows only.")]
internal static class MacOsMountPoints
{
    private const int EntryLength = 2168;
    private const int TypeOffset = 72;
    private const int TypeLength = 16;
    private const int PathOffset = 88;
    private const int SourceOffset = 1112;
    private const int PathLength = 1024;
    private const int DoNotWait = 2;

    // Room for mounts made between counting them and reading them.
    private const int SpareEntries = 8;

    /// <summary>Reads the mounts.</summary>
    /// <returns>The mounts in the system's order; none when it refuses.</returns>
    public static IReadOnlyList<MountPoint> Read()
    {
        int count = GetMounts(null, 0);
        byte[] buffer = new byte[(Math.Max(count, 0) + SpareEntries) * EntryLength];
        int filled = GetMounts(buffer, buffer.Length);
        return [.. Enumerable.Range(0, Math.Max(filled, 0)).Select(index => MountAt(buffer, index * EntryLength))];
    }

    private static MountPoint MountAt(byte[] buffer, int start) => new(
        TextAt(buffer, start + PathOffset, PathLength),
        TextAt(buffer, start + SourceOffset, PathLength),
        TextAt(buffer, start + TypeOffset, TypeLength));

    private static string TextAt(byte[] buffer, int start, int length)
    {
        ReadOnlySpan<byte> field = buffer.AsSpan(start, length);
        int end = field.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? field : field[..end]);
    }

    private static int GetMounts(byte[]? buffer, int length) =>
        RuntimeInformation.ProcessArchitecture == Architecture.X64 ? GetMountsX64(buffer, length, DoNotWait) : GetMountsArm64(buffer, length, DoNotWait);

    [DllImport("libc", EntryPoint = "getfsstat")]
    private static extern int GetMountsArm64([Out] byte[]? buffer, int length, int flags);

    [DllImport("libc", EntryPoint = "getfsstat$INODE64")]
    private static extern int GetMountsX64([Out] byte[]? buffer, int length, int flags);
}
