using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.Fd.Filters;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// Answers for Windows as fd's <c>faccess</c> crate does (ADR-0445): there is no pipe, socket or device to tell apart, and a file is
/// executable when its name ends in <c>.exe</c>, <c>.com</c>, <c>.bat</c> or <c>.cmd</c>, in lower case, or has no extension, and Windows
/// lets the user open it for execution. PATHEXT and what the file holds decide nothing.
/// </summary>
internal sealed class WindowsFdEntryTypeReader : IFdEntryTypeReader
{
    private const string DevicePrefix = @"\\.\";

    // FILE_GENERIC_EXECUTE. Nothing can be read or written through such a handle.
    private const uint GenericExecute = 0x001200A0;
    private const uint ShareReadWriteDelete = 7;
    private const uint OpenExisting = 3;
    private const uint BackupSemantics = 0x02000000;

    /// <inheritdoc/>
    public IFdEntryTypeReader ForOneSearch() => this;

    /// <inheritdoc/>
    public EntryKind ReadKind(string path) => EntryKind.File;

    /// <inheritdoc/>
    /// <remarks>
    /// fd opens the entry by its plain path, so that of <c>a</c>, not of <c>a␠</c>, decides (ADR-0397). A name Windows keeps for a
    /// device, such as <c>NUL</c>, is never opened.
    /// </remarks>
    public bool IsExecutable(string path, bool mayLeadToDirectory)
    {
        bool isNamedLikeProgram = IsNamedLikeProgram(path[(path.LastIndexOf('\\') + 1)..]);
        if (!isNamedLikeProgram && !mayLeadToDirectory)
        {
            return false;
        }

        if (Path.GetFullPath(path).StartsWith(DevicePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        // Directories need BackupSemantics.
        using SafeFileHandle handle = CreateFileW(ListedPath.OfPlainPath(path), GenericExecute, ShareReadWriteDelete, 0, OpenExisting, BackupSemantics, 0);
        return !handle.IsInvalid && (isNamedLikeProgram || File.GetAttributes(handle).HasFlag(FileAttributes.Directory));
    }

    /// <summary>Whether a file of this name can be a program to fd; a dot that starts the name starts no extension.</summary>
    /// <param name="name">The entry's own name, also when it is a link.</param>
    internal static bool IsNamedLikeProgram(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot <= 0 || name[(dot + 1)..] is "exe" or "com" or "bat" or "cmd";
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);
}
