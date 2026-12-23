using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>
/// Reads directories and symbolic links on Linux and macOS through the .NET runtime's own wrappers of <c>opendir</c>,
/// <c>readdir</c> and <c>readlink</c>, which are the same on every Unix (as ADR-0014), with each name's bytes as they are.
/// </summary>
/// <param name="statuses">Reads each entry's status from the directory it was opened in, so that no path is walked again.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. What it gives is turned into entries by
// UnixScanFiles, which is unit tested on every system; Unix/LibcDirectoryReaderTests run this one elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class LibcDirectoryReader(LibcFileStatusReader statuses) : IUnixDirectoryReader
{
    private const string Runtime = "libSystem.Native";
    private const int NoSuchFile = 2;
    private const int Interrupted = 4;
    private const int FirstLinkBufferLength = 256;
    private const int LongestLinkText = 1 << 20;

    // A directory's d_type is st_mode's type, 12 bits down.
    private const int TypeShift = 12;

    /// <summary>Makes a reader for this machine.</summary>
    /// <returns>The reader, or <see langword="null"/> on Windows and where <see cref="LibcFileStatusReader"/> has none.</returns>
    public static LibcDirectoryReader? ForThisMachine() =>
        LibcFileStatusReader.ForThisMachine() is { } statuses ? new LibcDirectoryReader(statuses) : null;

    /// <summary>Opens a file to read it, by its bytes, following a symbolic link.</summary>
    /// <param name="path">The file's absolute path.</param>
    /// <returns>The file.</returns>
    /// <exception cref="IOException">The system refuses.</exception>
    public static FileStream OpenFile(string path)
    {
        // The runtime's own number for O_CLOEXEC; reading only is 0.
        const int CloseOnExec = 0x10;
        nint descriptor = Open(PathBytes.NullTerminated(path), CloseOnExec, 0);
        return descriptor >= 0
            ? new FileStream(new Microsoft.Win32.SafeHandles.SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Read)
            : throw new IOException(ReasonOf(Marshal.GetLastPInvokeError()));
    }

    /// <inheritdoc/>
    public UnixDirectoryListing Read(string path)
    {
        nint stream = OpenDirectory(PathBytes.NullTerminated(path), out int error);
        if (stream == 0)
        {
            return new UnixDirectoryListing([], ReasonOf(error));
        }

        try
        {
            List<UnixDirectoryEntry> entries = [];
            int descriptor = LibcFileStatusReader.DescriptorOf(stream);
            while ((error = ReadNext(stream, out NativeEntry native)) == 0)
            {
                AddEntry(entries, descriptor, native);
            }

            // Below zero is the end of the directory.
            return new UnixDirectoryListing(entries, error > 0 ? ReasonOf(error) : null);
        }
        finally
        {
            _ = CloseDirectory(stream);
        }
    }

    /// <inheritdoc/>
    public string? ReadLinkText(string path)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        for (int length = FirstLinkBufferLength; length <= LongestLinkText; length *= 2)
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

    private static nint OpenDirectory(byte[] path, out int error)
    {
        nint stream;
        do
        {
            stream = OpenDirectoryStream(path);
            error = stream == 0 ? Marshal.GetLastPInvokeError() : 0;
        }
        while (error == Interrupted);
        return stream;
    }

    // As gdu, an entry gone since it was listed is left out only when the directory did not tell its type.
    private void AddEntry(List<UnixDirectoryEntry> entries, int descriptor, NativeEntry native)
    {
        byte[] name = NameOf(native);
        if (name is [(byte)'.', 0] or [(byte)'.', (byte)'.', 0])
        {
            return;
        }

        UnixFileStatus? status = statuses.ReadBelow(descriptor, name, out int error);
        if (status is not null || error != NoSuchFile || native.Type != 0)
        {
            entries.Add(new UnixDirectoryEntry(PathBytes.TextOf(name.AsSpan(0, name.Length - 1)), (uint)native.Type << TypeShift, status, status is null ? ReasonOf(error) : null));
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

    // Go words the system's text in lower case.
    private static string ReasonOf(int error)
    {
        string reason = Marshal.GetPInvokeErrorMessage(error);
        return char.ToLowerInvariant(reason[0]) + reason[1..];
    }

    [DllImport(Runtime, EntryPoint = "SystemNative_OpenDir", SetLastError = true)]
    private static extern nint OpenDirectoryStream(byte[] path);

    [DllImport(Runtime, EntryPoint = "SystemNative_ReadDir")]
    private static extern int ReadNext(nint stream, out NativeEntry entry);

    [DllImport(Runtime, EntryPoint = "SystemNative_CloseDir")]
    private static extern int CloseDirectory(nint stream);

    [DllImport(Runtime, EntryPoint = "SystemNative_ReadLink")]
    private static extern int ReadLink(byte[] path, [Out] byte[] buffer, int bufferLength);

    [DllImport(Runtime, EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern nint Open(byte[] path, int flags, int mode);

    /// <summary>The runtime's <c>DirectoryEntry</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct NativeEntry
    {
        public readonly nint Name;
        public readonly int NameLength;
        public readonly int Type;
    }
}
