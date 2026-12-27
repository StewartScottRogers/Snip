using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Makes clones, files that share their data on the disk, for <see cref="GduSharedExtentsDifferentialTests"/>: with the
/// <c>FICLONE</c> request on Linux and <c>clonefile</c> on macOS. Neither falls back to copying, as <see cref="File.Copy(string, string)"/> does.
/// </summary>
internal static class ClonedFiles
{
    /// <summary>The bytes of a file <see cref="Write"/> makes.</summary>
    public const int FileLength = 1024 * 1024;

    /// <summary>The bytes <see cref="Overwrite"/> changes: whole blocks on every file system.</summary>
    public const int PartLength = 64 * 1024;

    // _IOW(0x94, 9, int), from the kernel's linux/fs.h.
    private const nuint CloneWholeFile = 0x4004_9409;

    /// <summary>Tries a clone in a directory.</summary>
    /// <param name="directory">An existing directory, left as it was.</param>
    /// <returns><see langword="null"/> when its disk can clone, or the system's reason.</returns>
    public static string? FindWhyNot(string directory)
    {
        string original = Path.Combine(directory, "probe");
        string clone = Path.Combine(directory, "probe-clone");
        try
        {
            Write(original);
            Clone(original, clone);
            return null;
        }
        catch (Win32Exception refusal)
        {
            return refusal.Message;
        }
        finally
        {
            File.Delete(original);
            File.Delete(clone);
        }
    }

    /// <summary>Writes a new file of <see cref="FileLength"/> bytes without holes to the disk, on Linux in one extent.</summary>
    /// <remarks>
    /// btrfs shares an extent as a whole, so an expected size needs a known number of extents. Data alone gets as many as the
    /// kernel makes: it writes a file in pieces when a sync, of any program, comes between two of them. Space reserved
    /// beforehand is one extent however the data arrives, as long as the disk has that much free space in one place.
    /// </remarks>
    /// <param name="path">The new file.</param>
    public static void Write(string path) => WriteParts(path, FileMode.CreateNew, OperatingSystem.IsLinux() ? FileLength : 0, (byte)'x', (0, FileLength));

    /// <summary>Writes <see cref="FileLength"/> bytes to a file, in as many extents as the kernel makes.</summary>
    /// <param name="path">An empty file, which keeps its attributes. Reserved space would keep btrfs from compressing it.</param>
    public static void Fill(string path) => WriteParts(path, FileMode.Open, 0, (byte)'x', (0, FileLength));

    /// <summary>Writes a file of <see cref="FileLength"/> bytes to the disk, of which only the first and last parts are allocated.</summary>
    /// <param name="path">The new file.</param>
    public static void WriteWithHole(string path) =>
        WriteParts(path, FileMode.CreateNew, 0, (byte)'x', (0, PartLength), (FileLength - PartLength, PartLength));

    /// <summary>Changes <see cref="PartLength"/> bytes of a file on the disk.</summary>
    /// <param name="path">The file.</param>
    /// <param name="offset">Where the changed bytes start.</param>
    public static void Overwrite(string path, int offset) => WriteParts(path, FileMode.Open, 0, (byte)'y', (offset, PartLength));

    /// <summary>Clones a whole file.</summary>
    /// <param name="original">The file.</param>
    /// <param name="clone">The new file.</param>
    /// <exception cref="Win32Exception">The system refuses.</exception>
    public static void Clone(string original, string clone)
    {
        if (OperatingSystem.IsMacOS())
        {
            ThrowIfRefused(MacCloneFile(NullTerminated(original), NullTerminated(clone), 0));
            return;
        }

        using SafeFileHandle source = File.OpenHandle(original);
        using SafeFileHandle target = File.OpenHandle(clone, FileMode.CreateNew, FileAccess.Write);
        ThrowIfRefused(LinuxIoctl(target, CloneWholeFile, source.DangerousGetHandle()));
    }

    /// <summary>Gives a file a second name.</summary>
    /// <param name="existing">The file.</param>
    /// <param name="created">Its new name.</param>
    /// <exception cref="Win32Exception">The system refuses.</exception>
    public static void HardLink(string existing, string created) => ThrowIfRefused(
        OperatingSystem.IsMacOS()
            ? MacLink(NullTerminated(existing), NullTerminated(created))
            : LinuxLink(NullTerminated(existing), NullTerminated(created)));

    /// <summary>Has every file system write what it holds back, such as the space of deleted files.</summary>
    public static void WriteEverythingToDisk()
    {
        if (OperatingSystem.IsMacOS())
        {
            MacSync();
        }
        else
        {
            LinuxSync();
        }
    }

    // The length is set first, so that no file system allocates more than what is written.
    private static void WriteParts(string path, FileMode mode, long reserved, byte value, params (int Offset, int Length)[] parts)
    {
        using FileStream file = new(path, new FileStreamOptions { Mode = mode, Access = FileAccess.Write, PreallocationSize = reserved });
        file.SetLength(FileLength);
        foreach ((int offset, int length) in parts)
        {
            byte[] content = new byte[length];
            Array.Fill(content, value);
            file.Position = offset;
            file.Write(content);
        }

        file.Flush(flushToDisk: true);
    }

    private static byte[] NullTerminated(string path) => Encoding.UTF8.GetBytes(path + '\0');

    private static void ThrowIfRefused(int result)
    {
        if (result != 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    // ioctl takes variable arguments, which Linux passes as it does fixed ones on every 64-bit processor.
    [DllImport("libc.so.6", EntryPoint = "ioctl", SetLastError = true)]
    private static extern int LinuxIoctl(SafeFileHandle descriptor, nuint request, nint argument);

    [DllImport("libc.so.6", EntryPoint = "link", SetLastError = true)]
    private static extern int LinuxLink(byte[] existing, byte[] created);

    [DllImport("libc.so.6", EntryPoint = "sync")]
    private static extern void LinuxSync();

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "clonefile", SetLastError = true)]
    private static extern int MacCloneFile(byte[] original, byte[] clone, uint flags);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "link", SetLastError = true)]
    private static extern int MacLink(byte[] existing, byte[] created);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "sync")]
    private static extern void MacSync();
}
