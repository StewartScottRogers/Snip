using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.UnixPaths;

/// <summary>Reads files, links and directories on Linux and macOS by a path's bytes, through the .NET runtime's own wrappers of the C library.</summary>
// Not measured: coverage is measured on Windows only, where this cannot run; the tests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
public static class UnixFiles
{
    /// <summary>The library that holds the .NET runtime's wrappers.</summary>
    internal const string Runtime = "libSystem.Native";

    private const int NotPermitted = 1;
    private const int NoSuchFile = 2;
    private const int AccessDenied = 13;
    private const int FirstBufferLength = 256;
    private const int LongestText = 1 << 20;

    /// <summary>Opens a file to read it, following a symbolic link.</summary>
    /// <param name="path">The file's path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The file.</returns>
    /// <exception cref="IOException">The system refuses; <see cref="Exception.HResult"/> holds its <c>errno</c>.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the file.</exception>
    public static FileStream OpenFile(string path)
    {
        // The runtime's own number for O_CLOEXEC; reading only is 0.
        const int CloseOnExec = 0x10;
        nint descriptor = Open(PathBytes.NullTerminated(path), CloseOnExec, 0);
        return descriptor >= 0
            ? new FileStream(new SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Read)
            : throw FailureOf(Marshal.GetLastPInvokeError());
    }

    /// <summary>Lists the names a directory holds, <c>.</c> and <c>..</c> left out.</summary>
    /// <param name="directory">The directory's path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The names, in the order the directory gives them.</returns>
    /// <exception cref="DirectoryNotFoundException">Nothing is there.</exception>
    /// <exception cref="IOException">The directory cannot be read; <see cref="Exception.HResult"/> holds the system's <c>errno</c>.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the directory.</exception>
    public static IReadOnlyList<UnixEntryName> NamesIn(string directory)
    {
        using UnixDirectoryStream stream = UnixDirectoryStream.Open(directory, out int error) ?? throw DirectoryFailureOf(error);
        List<UnixEntryName> names = [];
        while (stream.TryReadNext(out byte[] name, out int type, out error))
        {
            names.Add(new UnixEntryName(PathBytes.TextOf(name.AsSpan(0, name.Length - 1)), type));
        }

        return error == 0 ? names : throw FailureOf(error);
    }

    /// <summary>Tells whether a directory holds nothing but <c>.</c> and <c>..</c>, reading no more than its first other entry.</summary>
    /// <param name="directory">The directory's path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    /// <exception cref="IOException">The directory cannot be read; <see cref="Exception.HResult"/> holds the system's <c>errno</c>.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not read the directory.</exception>
    public static bool IsEmptyDirectory(string directory)
    {
        using UnixDirectoryStream stream = UnixDirectoryStream.Open(directory, out int error) ?? throw DirectoryFailureOf(error);
        bool holdsEntry = stream.TryReadNext(out _, out _, out error);
        return error == 0 ? !holdsEntry : throw FailureOf(error);
    }

    /// <summary>Reads the text a symbolic link holds.</summary>
    /// <param name="path">The link's path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The text, read by <see cref="PathBytes"/>, or <see langword="null"/> when nothing there is a link or it cannot be read.</returns>
    public static string? ReadLinkText(string path)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        for (int length = FirstBufferLength; length <= LongestText; length *= 2)
        {
            byte[] buffer = new byte[length];
            int count = ReadLink(bytes, buffer, buffer.Length);
            if (count < buffer.Length)
            {
                return count < 0 ? null : PathBytes.TextOf(buffer.AsSpan(0, count));
            }
        }

        return null;
    }

    /// <summary>Gives the working directory's path as the system has it.</summary>
    /// <returns>The path, read by <see cref="PathBytes"/>.</returns>
    /// <exception cref="IOException">The working directory was deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not search it.</exception>
    public static string WorkingDirectory()
    {
        for (int length = FirstBufferLength; length <= LongestText; length *= 2)
        {
            byte[] buffer = new byte[length];
            if (GetWorkingDirectory(buffer, buffer.Length) != 0)
            {
                return PathBytes.TextOf(buffer.AsSpan(0, Array.IndexOf(buffer, (byte)0)));
            }
        }

        // .NET words the refusal, which a buffer that is too small cannot be told from here.
        return Directory.GetCurrentDirectory();
    }

    private static Exception DirectoryFailureOf(int error) =>
        error == NoSuchFile ? new DirectoryNotFoundException(Marshal.GetPInvokeErrorMessage(error)) { HResult = error } : FailureOf(error);

    // As .NET's own file functions tell a refusal: EACCES and EPERM have an exception of their own, whose cause holds the errno.
    private static Exception FailureOf(int error)
    {
        IOException failure = new(Marshal.GetPInvokeErrorMessage(error), error);
        return error is NotPermitted or AccessDenied ? new UnauthorizedAccessException(failure.Message, failure) : failure;
    }

    [DllImport(Runtime, EntryPoint = "SystemNative_ReadLink")]
    private static extern int ReadLink(byte[] path, [Out] byte[] buffer, int bufferLength);

    [DllImport(Runtime, EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern nint Open(byte[] path, int flags, int mode);

    [DllImport(Runtime, EntryPoint = "SystemNative_GetCwd")]
    private static extern nint GetWorkingDirectory([Out] byte[] buffer, int bufferLength);
}
