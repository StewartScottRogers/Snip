using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fd;

/// <summary>
/// Reads the user and group ids that own a file on Linux and macOS, without following a final
/// symbolic link, as fd's <c>--owner</c> reads its walk's metadata. The base class library has no
/// call for them, so this asks the runtime's own native shim, <c>SystemNative_LStat</c>, whose
/// <c>FileStatus</c> starts with two 32-bit fields (flags and mode) and then the user and group
/// ids (ADR-0028). Not for Windows, where fd has no <c>--owner</c>.
/// </summary>
// Not measured: coverage is measured on Windows only, where the shim has no lstat.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixFileOwnerReader
{
    // FileStatus is under 200 bytes in every .NET release; the spare room keeps a larger one safe.
    private const int StatusBufferLength = 512;
    private const int UserIdOffset = 8;
    private const int GroupIdOffset = 12;

    /// <summary>Reads who owns <paramref name="path"/>.</summary>
    /// <param name="path">The entry's full path.</param>
    /// <returns>The user and group ids, or <see langword="null"/> when the entry cannot be read.</returns>
    public static (uint UserId, uint GroupId)? Read(string path)
    {
        byte[] status = new byte[StatusBufferLength];
        return LStat(path, status) == 0
            ? (BitConverter.ToUInt32(status, UserIdOffset), BitConverter.ToUInt32(status, GroupIdOffset))
            : null;
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat")]
    private static extern int LStat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);
}
