using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.UnixPaths;

/// <summary>
/// An open directory on Linux or macOS, read through the .NET runtime's own wrappers of <c>opendir</c> and <c>readdir</c>, which are
/// the same on every Unix (as ADR-0014), with each name's bytes as they are.
/// </summary>
// Not measured: coverage is measured on Windows only, where this cannot run; the tests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
public sealed class UnixDirectoryStream : IDisposable
{
    private const int Interrupted = 4;

    private UnixDirectoryStream(nint handle) => Handle = handle;

    /// <summary>Gets the C library's <c>DIR</c> pointer.</summary>
    public nint Handle { get; private set; }

    /// <summary>Opens a directory, following a symbolic link.</summary>
    /// <param name="path">The directory's path, as <see cref="PathBytes"/> reads it.</param>
    /// <param name="error">The system's error number when it refuses, or 0.</param>
    /// <returns>The open directory, or <see langword="null"/> when the system refuses.</returns>
    public static UnixDirectoryStream? Open(string path, out int error)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        nint handle;
        do
        {
            handle = OpenDirectory(bytes);
            error = handle == 0 ? Marshal.GetLastPInvokeError() : 0;
        }
        while (error == Interrupted);
        return handle == 0 ? null : new UnixDirectoryStream(handle);
    }

    /// <summary>Reads the next name, <c>.</c> and <c>..</c> left out.</summary>
    /// <param name="name">The name's bytes with a NUL at the end, or none at the end of the directory.</param>
    /// <param name="type">Its type, as <see cref="UnixEntryName.Type"/> has it.</param>
    /// <param name="error">The system's error number when the directory cannot be read further, or 0.</param>
    /// <returns><see langword="false"/> at the end of the directory and when it cannot be read further.</returns>
    public bool TryReadNext(out byte[] name, out int type, out int error)
    {
        int result;
        while ((result = ReadNext(Handle, out NativeEntry native)) == 0)
        {
            name = NameOf(native);
            if (name is not ([(byte)'.', 0] or [(byte)'.', (byte)'.', 0]))
            {
                (type, error) = (native.Type, 0);
                return true;
            }
        }

        // Below zero is the end of the directory.
        (name, type, error) = ([], 0, Math.Max(result, 0));
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Handle != 0)
        {
            _ = CloseDirectory(Handle);
            Handle = 0;
        }
    }

    // Copied at once, NUL included: the next read may write over it. A length below zero means that a NUL ends the name.
    private static byte[] NameOf(NativeEntry native)
    {
        int length = Math.Max(native.NameLength, 0);
        while (native.NameLength < 0 && Marshal.ReadByte(native.Name, length) != 0)
        {
            length++;
        }

        byte[] name = new byte[length + 1];
        Marshal.Copy(native.Name, name, 0, length);
        return name;
    }

    [DllImport(UnixFiles.Runtime, EntryPoint = "SystemNative_OpenDir", SetLastError = true)]
    private static extern nint OpenDirectory(byte[] path);

    [DllImport(UnixFiles.Runtime, EntryPoint = "SystemNative_ReadDir")]
    private static extern int ReadNext(nint stream, out NativeEntry entry);

    [DllImport(UnixFiles.Runtime, EntryPoint = "SystemNative_CloseDir")]
    private static extern int CloseDirectory(nint stream);

    /// <summary>The runtime's <c>DirectoryEntry</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeEntry
    {
        public readonly nint Name;
        public readonly int NameLength;
        public readonly int Type;
    }
}
