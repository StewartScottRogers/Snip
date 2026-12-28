using System.Runtime.InteropServices;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads a file's birth time on Linux, where <c>stat</c> has none, through the C library's <c>statx</c>, whose
/// <c>struct statx</c> layout is the same on every processor (ADR-0552). The time is null when the file system records
/// none, when the call is refused (an old kernel, a seccomp filter) and when the C library has no <c>statx</c>.
/// </summary>
internal static class LinuxBirthTime
{
    private const int CurrentDirectory = -100;
    private const int DoNotFollowLink = 0x100;
    private const uint BirthTimeMask = 0x800;
    private const int BufferLength = 256;
    private const int MaskOffset = 0;
    private const int SecondsOffset = 80;
    private const int NanosecondsOffset = 88;

    /// <summary>The shape of <c>statx</c>: fills <paramref name="buffer"/> and returns 0, or returns -1.</summary>
    internal delegate int StatxCall(int directory, byte[] path, int flags, uint mask, byte[] buffer);

    /// <summary>
    /// Returns the birth time of <paramref name="path"/>, NUL-terminated bytes, or of what it leads to when
    /// <paramref name="followLink"/> is true; null when there is none to give.
    /// </summary>
    public static DateTimeOffset? Read(byte[] path, bool followLink) => Read(path, followLink, CLibraryStatx);

    /// <summary>As <see cref="Read(byte[], bool)"/>, asking <paramref name="statx"/>.</summary>
    internal static DateTimeOffset? Read(byte[] path, bool followLink, StatxCall statx)
    {
        byte[] buffer = new byte[BufferLength];
        try
        {
            int flags = followLink ? 0 : DoNotFollowLink;
            return statx(CurrentDirectory, path, flags, BirthTimeMask, buffer) == 0 ? BirthTime(buffer) : null;
        }
        catch (Exception missing) when (missing is EntryPointNotFoundException or DllNotFoundException)
        {
            return null;
        }
    }

    // The returned mask says what the file system filled in.
    private static DateTimeOffset? BirthTime(byte[] buffer) =>
        (BitConverter.ToUInt32(buffer, MaskOffset) & BirthTimeMask) != 0
            ? UnixTimestamp.ToTime(BitConverter.ToInt64(buffer, SecondsOffset), BitConverter.ToUInt32(buffer, NanosecondsOffset))
            : null;

    [DllImport("libc", EntryPoint = "statx")]
    private static extern int CLibraryStatx(int directory, byte[] path, int flags, uint mask, [Out] byte[] buffer);
}
