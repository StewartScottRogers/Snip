using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// The disk on Windows. Paths are given to the system in their <c>\\?\</c> form, so that a name such as <c>notes.</c> is
/// not taken for <c>notes</c>, another file.
/// </summary>
internal sealed class WindowsDeletionFiles : IDeletionFiles
{
    private const int FileNotFound = 2;
    private const int PathNotFound = 3;
    private const uint NameSurrogate = 0x20000000;

    private static readonly EnumerationOptions Everything = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public bool IsWindows => true;

    /// <inheritdoc/>
    public char DirectorySeparator => '\\';

    /// <inheritdoc/>
    public DiskEntryKind KindOf(string path) =>
        Kernel32Entries.ReadAttributes(Verbatim(path), out FileAttributes attributes, out uint reparseTag) switch
        {
            0 => KindOf(attributes, reparseTag),
            FileNotFound or PathNotFound => DiskEntryKind.Missing,
            _ => DiskEntryKind.File,
        };

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory, out string? failure)
    {
        List<string> names = [];
        failure = Try(() => names.AddRange(Directory.EnumerateFileSystemEntries(Verbatim(directory), "*", Everything).Select(path => Path.GetFileName(path))));
        return names;
    }

    /// <inheritdoc/>
    public string? DeleteEntry(string path, bool isDirectory)
    {
        int error = Kernel32Entries.Delete(Verbatim(path));
        return error is 0 or FileNotFound or PathNotFound ? null : Marshal.GetPInvokeErrorMessage(error);
    }

    /// <inheritdoc/>
    public string? LookAt(string path) => Try(() => Open(path, FileAccess.Read).Dispose());

    /// <inheritdoc/>
    public string? Truncate(string path) => Try(() =>
    {
        using SafeFileHandle file = Open(path, FileAccess.Write);
        RandomAccess.SetLength(file, 0);
    });

    /// <summary>
    /// The kind of an entry with these attributes. A reparse point that stands for another place - a symbolic link, a
    /// junction, a mounted volume - is a link; any other, such as a cloud file's, is the file or directory it seems.
    /// </summary>
    /// <param name="attributes">The attributes.</param>
    /// <param name="reparseTag">The reparse tag.</param>
    internal static DiskEntryKind KindOf(FileAttributes attributes, uint reparseTag)
    {
        if (attributes.HasFlag(FileAttributes.ReparsePoint) && (reparseTag & NameSurrogate) != 0)
        {
            return DiskEntryKind.Link;
        }

        return attributes.HasFlag(FileAttributes.Directory) ? DiskEntryKind.Directory : DiskEntryKind.File;
    }

    /// <summary>A path in the form Windows takes as it is, without a length limit.</summary>
    /// <param name="path">The absolute path.</param>
    internal static string Verbatim(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    private static SafeFileHandle Open(string path, FileAccess access) =>
        File.OpenHandle(Verbatim(path), FileMode.Open, access, FileShare.ReadWrite | FileShare.Delete);

    private static string? Try(Action work)
    {
        try
        {
            work();
            return null;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            // The low half of the HRESULT is the system's error code.
            return Marshal.GetPInvokeErrorMessage(failure.HResult & 0xFFFF);
        }
    }
}
