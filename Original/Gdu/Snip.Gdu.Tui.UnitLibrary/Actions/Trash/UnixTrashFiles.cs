using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.SideEffects;
using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// The disk on Linux, and on a Unix that is not macOS, by the bytes of each path (ADR-0297): the .NET runtime's own
/// wrappers of <c>stat</c> and <c>open</c>, and the C library's <c>mkdir</c>, <c>rename</c>, <c>renameat2</c>,
/// <c>symlink</c>, <c>unlink</c> and <c>rmdir</c>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs only off Windows, where UnixTrashFilesTests run it on Linux; coverage is measured on Windows only.")]
internal sealed class UnixTrashFiles : ITrashFiles
{
    private const string Runtime = "libSystem.Native";

    private const int NoEntry = 2;
    private const int InputOutput = 5;
    private const int AccessDenied = 13;
    private const int Exists = 17;
    private const int InvalidArgument = 22;
    private const int NotImplemented = 38;
    private const int NotSupported = 95;

    // The runtime's FileStatus is under 128 bytes; its second field is st_mode.
    private const int StatusLength = 256;
    private const int ModeOffset = 4;
    private const int PermissionMask = 511;
    private const int TypeMask = 0xF000;

    // The runtime's own numbers for O_WRONLY, O_CLOEXEC, O_CREAT and O_EXCL.
    private const int CreateForWriting = 0x1 | 0x10 | 0x20 | 0x40;

    private const int FromWorkingDirectory = -100;
    private const uint NoReplace = 1;

    /// <inheritdoc/>
    public int FindDirectory(string path, out bool isDirectory)
    {
        byte[] status = new byte[StatusLength];
        int error = ErrorOf(ReadStatus(PathBytes.NullTerminated(path), status));
        isDirectory = error == 0 && (ModeOf(status) & TypeMask) == 0x4000;
        return error;
    }

    /// <inheritdoc/>
    public int Look(string path, out TrashEntry entry)
    {
        byte[] status = new byte[StatusLength];
        int error = ErrorOf(ReadLinkStatus(PathBytes.NullTerminated(path), status));
        int mode = error == 0 ? ModeOf(status) : 0;
        (TrashEntryType type, string text) = (mode & TypeMask) switch
        {
            0x4000 => (TrashEntryType.Directory, string.Empty),
            0x8000 => (TrashEntryType.File, string.Empty),
            0xA000 => (TrashEntryType.Link, string.Empty),
            0x1000 => (TrashEntryType.Special, "p---------"),
            0xC000 => (TrashEntryType.Special, "S---------"),
            0x2000 => (TrashEntryType.Special, "Dc---------"),
            _ => (TrashEntryType.Special, "D---------"),
        };
        entry = new TrashEntry(type, mode & PermissionMask, text);
        return error;
    }

    /// <inheritdoc/>
    public int MakeDirectory(string path, int permissions)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        return ErrorOf(MakeOneDirectory(PathBytes.NullTerminated(path), permissions));
    }

    /// <inheritdoc/>
    public int CreateFile(string path, byte[] content) => Write(path, 384, file => file.Write(content)); // 0o600

    /// <inheritdoc/>
    public int Rename(string from, string to)
    {
        byte[] source = PathBytes.NullTerminated(from);
        byte[] destination = PathBytes.NullTerminated(to);
        int error = RenameWithoutReplacing(from, source, destination);
        if (error is not (InvalidArgument or NotImplemented or NotSupported))
        {
            return error;
        }

        // Some file systems and kernels know no flag: as gdu, look first and rename plainly.
        int there = Look(to, out _);
        if (there != NoEntry)
        {
            return there == 0 ? Exists : there;
        }

        SideEffectGate.ThrowIfFileWriteRefused(from);
        return ErrorOf(RenamePlainly(source, destination));
    }

    /// <inheritdoc/>
    public int CopyFile(string from, string to, int permissions)
    {
        try
        {
            using FileStream source = UnixFiles.OpenFile(from);
            return Write(to, permissions, source.CopyTo);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return NumberOf(failure);
        }
    }

    /// <inheritdoc/>
    public int CopyLink(string from, string to)
    {
        if (UnixFiles.ReadLinkText(from) is not string target)
        {
            return InputOutput;
        }

        SideEffectGate.ThrowIfFileWriteRefused(to);
        return ErrorOf(MakeLink(PathBytes.NullTerminated(target), PathBytes.NullTerminated(to)));
    }

    /// <inheritdoc/>
    public int ListNames(string directory, out IReadOnlyList<string> names)
    {
        try
        {
            names = [.. UnixFiles.NamesIn(directory).Select(entry => entry.Name)];
            return 0;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            names = [];
            return NumberOf(failure);
        }
    }

    /// <inheritdoc/>
    public int Remove(string path, bool isDirectory)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        SideEffectGate.ThrowIfFileWriteRefused(path);
        return ErrorOf(isDirectory ? RemoveDirectory(bytes) : Unlink(bytes));
    }

    /// <inheritdoc/>
    public string Reason(int error)
    {
        string reason = Marshal.GetPInvokeErrorMessage(error);
        return char.ToLowerInvariant(reason[0]) + reason[1..];
    }

    private static int Write(string path, int permissions, Action<FileStream> content)
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        nint descriptor = OpenDescriptor(PathBytes.NullTerminated(path), CreateForWriting, permissions);
        if (descriptor < 0)
        {
            return Marshal.GetLastPInvokeError();
        }

        try
        {
            SideEffectGate.ThrowIfFileWriteRefused(path);
            using FileStream file = new(new SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Write);
            content(file);
            return 0;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            SideEffectGate.ThrowIfFileWriteRefused(path);
            _ = Unlink(PathBytes.NullTerminated(path));
            return NumberOf(failure);
        }
    }

    // .NET keeps the system's error number in the exception, or in the one inside it.
    private static int NumberOf(Exception failure)
    {
        int number = (failure.InnerException ?? failure).HResult;
        if (number > 0)
        {
            return number;
        }

        return failure is UnauthorizedAccessException ? AccessDenied : InputOutput;
    }

    private static int RenameWithoutReplacing(string from, byte[] source, byte[] destination)
    {
        try
        {
            SideEffectGate.ThrowIfFileWriteRefused(from);
            return ErrorOf(RenameAt(FromWorkingDirectory, source, FromWorkingDirectory, destination, NoReplace));
        }
        catch (EntryPointNotFoundException)
        {
            return NotImplemented;
        }
    }

    private static int ErrorOf(int result) => result == 0 ? 0 : Marshal.GetLastPInvokeError();

    // The runtime writes the status in the machine's byte order, which is little-endian wherever .NET runs Snip.
    private static int ModeOf(byte[] status) => BinaryPrimitives.ReadInt32LittleEndian(status.AsSpan(ModeOffset));

    [DllImport(Runtime, EntryPoint = "SystemNative_Stat", SetLastError = true)]
    private static extern int ReadStatus(byte[] path, [Out] byte[] status);

    [DllImport(Runtime, EntryPoint = "SystemNative_LStat", SetLastError = true)]
    private static extern int ReadLinkStatus(byte[] path, [Out] byte[] status);

    [DllImport(Runtime, EntryPoint = "SystemNative_Open", SetLastError = true)]
    private static extern nint OpenDescriptor(byte[] path, int flags, int mode);

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int MakeOneDirectory(byte[] path, int mode);

    [DllImport("libc", EntryPoint = "renameat2", SetLastError = true)]
    private static extern int RenameAt(int fromDirectory, byte[] from, int toDirectory, byte[] to, uint flags);

    [DllImport("libc", EntryPoint = "rename", SetLastError = true)]
    private static extern int RenamePlainly(byte[] from, byte[] to);

    [DllImport("libc", EntryPoint = "symlink", SetLastError = true)]
    private static extern int MakeLink(byte[] target, byte[] path);

    [DllImport("libc", EntryPoint = "unlink", SetLastError = true)]
    private static extern int Unlink(byte[] path);

    [DllImport("libc", EntryPoint = "rmdir", SetLastError = true)]
    private static extern int RemoveDirectory(byte[] path);
}
