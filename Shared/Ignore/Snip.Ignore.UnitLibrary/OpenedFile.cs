using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Ignore;

/// <summary>
/// Tells a regular file from a named pipe, a socket or a device, whose reader could wait for ever or never come to an end, and
/// reads an open one. .NET has no way to ask, so Unix is asked through the runtime's own <c>stat</c> wrappers, whose
/// <c>FileStatus</c> starts with two 32-bit fields, flags and mode, on each platform (ADR-0014).
/// </summary>
internal static class OpenedFile
{
    // Win32's ERROR_FILE_TOO_LARGE as an HRESULT, and errno's EFBIG, which is the same on Linux and macOS.
    private const int WindowsFileTooLarge = unchecked((int)0x800700DF);
    private const int UnixFileTooLarge = 27;

    private const uint WindowsDiskFile = 1;
    private const int FileTypeMask = 0xF000;
    private const int RegularFile = 0x8000;

    /// <summary>
    /// Whether opening <paramref name="path"/> cannot wait: opening a named pipe on Unix waits until something writes to it.
    /// Nothing is opened to find out. On Windows no file waits to be opened.
    /// </summary>
    /// <param name="path">A full path; links are followed.</param>
    // Not measured: coverage is measured on Windows only, where the other platforms' arm cannot run.
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static bool OpensWithoutWaiting(string path) =>
        OperatingSystem.IsWindows() || (DescribePath(path, out FileStatus status) == 0 && IsRegularMode(status));

    /// <summary>Whether <paramref name="file"/> is a regular file.</summary>
    /// <param name="file">The open file.</param>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static bool IsRegular(SafeFileHandle file) => OperatingSystem.IsWindows()
        ? GetFileType(file) == WindowsDiskFile
        : DescribeOpenFile(file, out FileStatus status) == 0 && IsRegularMode(status);

    /// <summary>Reads <paramref name="file"/> from its start to its end.</summary>
    /// <param name="file">The open file.</param>
    /// <param name="limit">The most bytes it may hold.</param>
    /// <exception cref="IOException">It holds more, or cannot be read.</exception>
    public static byte[] ReadToEnd(SafeFileHandle file, int limit)
    {
        using FileStream stream = new(file, FileAccess.Read, bufferSize: 0);

        // A pipe has no length, and a device may say that it has none.
        long length = stream.CanSeek ? stream.Length : 0;
        ThrowWhenOver(limit, length);
        using MemoryStream content = new((int)length);
        byte[] buffer = new byte[81_920];
        for (int count = stream.Read(buffer); count > 0; count = stream.Read(buffer))
        {
            ThrowWhenOver(limit, content.Length + count);
            content.Write(buffer, 0, count);
        }

        return content.Length == content.Capacity ? content.GetBuffer() : content.ToArray();
    }

    private static void ThrowWhenOver(int limit, long length)
    {
        if (length > limit)
        {
            throw new IOException($"The file holds more than {limit} bytes.", TooLargeCode());
        }
    }

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static int TooLargeCode() => OperatingSystem.IsWindows() ? WindowsFileTooLarge : UnixFileTooLarge;

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    private static bool IsRegularMode(FileStatus status) => (status.Mode & FileTypeMask) == RegularFile;

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetFileType(SafeFileHandle file);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_FStat")]
    private static extern int DescribeOpenFile(SafeFileHandle file, out FileStatus status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int DescribePath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out FileStatus status);

    /// <summary>The field used here of the runtime's <c>FileStatus</c>, with room to spare after it.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 512)]
    private struct FileStatus
    {
        [FieldOffset(4)]
        public int Mode;
    }
}
