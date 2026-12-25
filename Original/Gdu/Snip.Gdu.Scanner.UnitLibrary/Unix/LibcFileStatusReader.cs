using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;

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

    private const int Interrupted = 4;

    // AT_SYMLINK_NOFOLLOW of each system.
    private const int LinuxNoFollow = 0x100;
    private const int MacNoFollow = 0x20;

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
            return Call(PathBytes.NullTerminated(path), buffer) == 0 ? _layout.Decode(buffer) : null;
        }
        catch (Exception failure) when (failure is DllNotFoundException or EntryPointNotFoundException)
        {
            return null;
        }
    }

    /// <summary>Gives the descriptor an open directory stream reads through; the stream owns it.</summary>
    /// <param name="directoryStream">What <c>opendir</c> gave.</param>
    /// <returns>The descriptor.</returns>
    public static int DescriptorOf(nint directoryStream) =>
        OperatingSystem.IsMacOS() ? MacDescriptorOf(directoryStream) : LinuxDescriptorOf(directoryStream);

    /// <summary>Reads the status of an entry of an open directory without following a symbolic link (<c>fstatat</c>).</summary>
    /// <param name="directory">The directory's descriptor.</param>
    /// <param name="name">The entry's name, with a NUL at the end.</param>
    /// <param name="error">The system's error number when it refuses, or 0.</param>
    /// <returns>Its status, or <see langword="null"/> when the system refuses.</returns>
    public UnixFileStatus? ReadBelow(int directory, byte[] name, out int error)
    {
        byte[] buffer = new byte[StatLayout.BufferLength];
        do
        {
            error = CallBelow(directory, name, buffer) == 0 ? 0 : Marshal.GetLastPInvokeError();
        }
        while (error == Interrupted);
        return error == 0 ? _layout.Decode(buffer) : null;
    }

    private int CallBelow(int directory, byte[] name, byte[] buffer) => _function switch
    {
        LStatFunction.LinuxLStat => LinuxFStatAt(directory, name, buffer, LinuxNoFollow),
        LStatFunction.LinuxLegacyLStatVersion1 => LinuxLegacyFStatAt(1, directory, name, buffer, LinuxNoFollow),
        LStatFunction.LinuxLegacyLStatVersion0 => LinuxLegacyFStatAt(0, directory, name, buffer, LinuxNoFollow),
        LStatFunction.MacLStat => MacFStatAt(directory, name, buffer, MacNoFollow),
        _ => MacFStatAtInode64(directory, name, buffer, MacNoFollow),
    };

    private int Call(byte[] path, byte[] buffer) => _function switch
    {
        LStatFunction.LinuxLStat => LinuxLStat(path, buffer),
        LStatFunction.LinuxLegacyLStatVersion1 => LinuxLegacyLStat(1, path, buffer),
        LStatFunction.LinuxLegacyLStatVersion0 => LinuxLegacyLStat(0, path, buffer),
        LStatFunction.MacLStat => MacLStat(path, buffer),
        _ => MacLStatInode64(path, buffer),
    };

    [DllImport(LinuxLibrary, EntryPoint = "dirfd")]
    private static extern int LinuxDescriptorOf(nint directoryStream);

    [DllImport(MacLibrary, EntryPoint = "dirfd")]
    private static extern int MacDescriptorOf(nint directoryStream);

    [DllImport(LinuxLibrary, EntryPoint = "fstatat", SetLastError = true)]
    private static extern int LinuxFStatAt(int directory, byte[] name, [Out] byte[] buffer, int flags);

    [DllImport(LinuxLibrary, EntryPoint = "__fxstatat", SetLastError = true)]
    private static extern int LinuxLegacyFStatAt(int version, int directory, byte[] name, [Out] byte[] buffer, int flags);

    [DllImport(MacLibrary, EntryPoint = "fstatat", SetLastError = true)]
    private static extern int MacFStatAt(int directory, byte[] name, [Out] byte[] buffer, int flags);

    [DllImport(MacLibrary, EntryPoint = "fstatat$INODE64", SetLastError = true)]
    private static extern int MacFStatAtInode64(int directory, byte[] name, [Out] byte[] buffer, int flags);

    [DllImport(LinuxLibrary, EntryPoint = "lstat")]
    private static extern int LinuxLStat(byte[] path, [Out] byte[] buffer);

    [DllImport(LinuxLibrary, EntryPoint = "__lxstat")]
    private static extern int LinuxLegacyLStat(int version, byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "lstat")]
    private static extern int MacLStat(byte[] path, [Out] byte[] buffer);

    [DllImport(MacLibrary, EntryPoint = "lstat$INODE64")]
    private static extern int MacLStatInode64(byte[] path, [Out] byte[] buffer);
}
