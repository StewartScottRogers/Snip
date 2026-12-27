using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Ripgrep;

/// <summary>
/// What kind of file the process's standard streams and a path are, which no System.IO type tells. Unix is asked through
/// the .NET runtime's own <c>stat</c> wrappers, as Snip.Walk does (ADR-0014).
/// </summary>
// Not measured: the answers depend on how the test host was started and on the platform. Tests inject their own.
[ExcludeFromCodeCoverage(Justification = "Asks the operating system about the real process; the command's tests inject their own answers.")]
internal static class ProcessFiles
{
    private const uint DiskFile = 1;
    private const uint Pipe = 3;
    private const int InputHandle = -10;
    private const int OutputHandle = -11;

    private const int TypeMask = 0xF000;
    private const int RegularFile = 0x8000;
    private const int NamedPipe = 0x1000;
    private const int Socket = 0xC000;

    /// <summary>Whether the process's standard input is a file or pipe (or on Unix a socket): ripgrep's test for searching it.</summary>
    public static bool StandardInputIsReadable()
    {
        if (OperatingSystem.IsWindows())
        {
            return GetFileType(GetStdHandle(InputHandle)) is DiskFile or Pipe;
        }

        return DescribeOpenFile(0, out FileStatus status) == 0 && (status.Mode & TypeMask) is RegularFile or NamedPipe or Socket;
    }

    /// <summary>The file the process's standard output is redirected to; null when it is not a file.</summary>
    public static FileIdentity? FindStandardOutputFile()
    {
        if (OperatingSystem.IsWindows())
        {
            nint handle = GetStdHandle(OutputHandle);
            return GetFileType(handle) == DiskFile && GetFileInformationByHandle(handle, out FileInformation information)
                ? new FileIdentity(information.VolumeSerialNumber, ((ulong)information.FileIndexHigh << 32) | information.FileIndexLow)
                : null;
        }

        return DescribeOpenFile(1, out FileStatus status) == 0 && (status.Mode & TypeMask) == RegularFile
            ? new FileIdentity(status.Device, status.Inode)
            : null;
    }

    /// <summary>Whether <paramref name="path"/> leads to a regular file. On Windows every file in a directory is one.</summary>
    /// <param name="path">The full path.</param>
    public static bool IsRegularFile(string path) =>
        OperatingSystem.IsWindows() || DescribePath(PathBytes.NullTerminated(path), out FileStatus status) != 0 || (status.Mode & TypeMask) == RegularFile;

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern nint GetStdHandle(int which);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetFileType(nint handle);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(nint handle, out FileInformation information);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_FStat")]
    private static extern int DescribeOpenFile(nint descriptor, out FileStatus status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int DescribePath(byte[] path, out FileStatus status);

    /// <summary>Windows' <c>BY_HANDLE_FILE_INFORMATION</c>.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 52)]
    private struct FileInformation
    {
        [FieldOffset(28)]
        public uint VolumeSerialNumber;

        [FieldOffset(44)]
        public uint FileIndexHigh;

        [FieldOffset(48)]
        public uint FileIndexLow;
    }

    /// <summary>The fields used here of the runtime's <c>FileStatus</c>, with room to spare after them.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct FileStatus
    {
        [FieldOffset(4)]
        public int Mode;

        [FieldOffset(88)]
        public ulong Device;

        [FieldOffset(104)]
        public ulong Inode;
    }
}
