using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using Snip.Duff.Grouping;
using Snip.UnixPaths;

namespace Snip.Duff;

/// <summary><c>lstat</c> and <c>stat</c> on Linux and macOS, through the .NET runtime's own native shim.</summary>
// Not measured: coverage is measured on Windows only, where this cannot run.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixDuffFileStatus
{
    private const int FileTypeMask = 0xF000;

    private static readonly Dictionary<int, DuffPathKind> Kinds = new()
    {
        [0x8000] = DuffPathKind.Regular,
        [0x4000] = DuffPathKind.Directory,
        [0xA000] = DuffPathKind.SymbolicLink,
        [0x1000] = DuffPathKind.NamedPipe,
        [0x6000] = DuffPathKind.BlockDevice,
        [0x2000] = DuffPathKind.CharacterDevice,
        [0xC000] = DuffPathKind.Socket,
    };

    /// <summary>Reads <paramref name="path"/>'s status, following a link when <paramref name="followLink"/> is set.</summary>
    public static DuffPathStatus Read(string path, bool followLink)
    {
        // By its bytes: as text, a byte that is not UTF-8 would name another file.
        byte[] name = PathBytes.NullTerminated(path);
        int result = followLink ? Stat(name, out FileStatus status) : LStat(name, out status);
        if (result != 0)
        {
            // Read first: looking up the message replaces the saved error. The message is strerror's.
            int error = Marshal.GetLastPInvokeError();
            throw new IOException(Marshal.GetPInvokeErrorMessage(error), error);
        }

        DuffPathKind kind = Kinds.GetValueOrDefault(status.Mode & FileTypeMask, DuffPathKind.Unknown);
        return new DuffPathStatus(kind, status.Size, new DuffFileIdentity(status.Device, status.Inode));
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int Stat(byte[] path, out FileStatus status);

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int LStat(byte[] path, out FileStatus status);

    [StructLayout(LayoutKind.Explicit, Size = 256)]
    private struct FileStatus
    {
        [FieldOffset(4)]
        public int Mode;

        [FieldOffset(16)]
        public long Size;

        [FieldOffset(88)]
        public ulong Device;

        [FieldOffset(104)]
        public ulong Inode;
    }
}
