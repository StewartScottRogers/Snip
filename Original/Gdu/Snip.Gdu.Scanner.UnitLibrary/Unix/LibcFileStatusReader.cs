using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// Reads an entry's <c>lstat</c> from the C library on Linux (glibc) and macOS, into a byte buffer decoded by the
/// machine's <see cref="StatLayout"/> (ADR-0142). The parameters are byte arrays only, so Native AOT compiles each call
/// ahead of time without runtime marshalling.
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run. Its decoding (StatLayout) and its use
// (SystemScanFileSystem) are unit tested on every system; Unix/SystemScanFileSystemOnUnixTests run this one elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class LibcFileStatusReader : IUnixFileStatusReader
{
    private const string LinuxLibrary = "libc.so.6";
    private const string MacLibrary = "/usr/lib/libSystem.B.dylib";

    private readonly StatLayout _layout;
    private readonly LStatFunction _function;

    private LibcFileStatusReader(StatLayout layout, LStatFunction function)
    {
        _layout = layout;
        _function = function;
    }

    /// <summary>Makes a reader for this machine, choosing the first function its C library exports.</summary>
    /// <returns>The reader, or <see langword="null"/> on Windows, an unknown processor or a C library without one.</returns>
    public static LibcFileStatusReader? ForThisMachine()
    {
        StatLayout? layout = StatLayout.For(OperatingSystem.IsLinux(), OperatingSystem.IsMacOS(), RuntimeInformation.ProcessArchitecture);
        return layout?.Functions
            .Select(function => new LibcFileStatusReader(layout, function))
            .FirstOrDefault(reader => reader.ReadWithoutFollowing("/") is { Inode: not 0 });
    }

    /// <inheritdoc/>
    public UnixFileStatus? ReadWithoutFollowing(string path)
    {
        byte[] buffer = new byte[StatLayout.BufferLength];
        try
        {
            return Call(NullTerminatedUtf8(path), buffer) == 0 ? _layout.Decode(buffer) : null;
        }
        catch (Exception failure) when (failure is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    private static byte[] NullTerminatedUtf8(string path)
    {
        byte[] bytes = new byte[Encoding.UTF8.GetByteCount(path) + 1];
        Encoding.UTF8.GetBytes(path, bytes);
        return bytes;
    }

    private int Call(byte[] path, byte[] buffer) => _function switch
    {
        LStatFunction.LinuxLStat => LinuxLStat(path, buffer),
        LStatFunction.LinuxLegacyLStatVersion1 => LinuxLegacyLStat(1, path, buffer),
        LStatFunction.LinuxLegacyLStatVersion0 => LinuxLegacyLStat(0, path, buffer),
        LStatFunction.MacLStat => MacLStat(path, buffer),
        _ => MacLStatInode64(path, buffer),
    };

    [DllImport(LinuxLibrary, EntryPoint = "lstat")]
    private static extern int LinuxLStat(byte[] path, [Out] byte[] buffer);

    [DllImport(LinuxLibrary, EntryPoint = "__lxstat")]
    private static extern int LinuxLegacyLStat(int version, byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "lstat")]
    private static extern int MacLStat(byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "lstat$INODE64")]
    private static extern int MacLStatInode64(byte[] path, [Out] byte[] buffer);
}
