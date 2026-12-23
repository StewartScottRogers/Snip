using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>The disk on Linux and macOS.</summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where UnixDeletionFilesTests run it; coverage is measured on Windows only.")]
internal sealed class UnixDeletionFiles : IDeletionFiles
{
    private static readonly EnumerationOptions Everything = new() { AttributesToSkip = 0, IgnoreInaccessible = false };

    /// <inheritdoc/>
    public bool IsWindows => false;

    /// <inheritdoc/>
    public char DirectorySeparator => '/';

    /// <inheritdoc/>
    public DiskEntryKind KindOf(string path)
    {
        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            return attributes.HasFlag(FileAttributes.ReparsePoint) ? DiskEntryKind.Link
                : attributes.HasFlag(FileAttributes.Directory) ? DiskEntryKind.Directory
                : DiskEntryKind.File;
        }
        catch (Exception failure) when (failure is FileNotFoundException or DirectoryNotFoundException)
        {
            return DiskEntryKind.Missing;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return DiskEntryKind.File;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<string> ListNames(string directory, out string? failure)
    {
        List<string> names = [];
        failure = Try(() => names.AddRange(Directory.EnumerateFileSystemEntries(directory, "*", Everything).Select(path => Path.GetFileName(path))));
        return names;
    }

    /// <inheritdoc/>
    public string? DeleteEntry(string path, bool isDirectory)
    {
        string? failure = Try(() =>
        {
            if (isDirectory)
            {
                Directory.Delete(path);
            }
            else
            {
                File.Delete(path);
            }
        });
        return KindOf(path) == DiskEntryKind.Missing ? null : failure;
    }

    /// <inheritdoc/>
    public string? LookAt(string path) => null;

    /// <inheritdoc/>
    public string? Truncate(string path) => Try(() =>
    {
        using SafeFileHandle file = File.OpenHandle(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        RandomAccess.SetLength(file, 0);
    });

    private static string? Try(Action work)
    {
        try
        {
            work();
            return null;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            return ReasonOf(failure);
        }
    }

    // .NET keeps the system's error number in the exception, or in the one inside it, except where it only says that
    // access was denied. Go words the system's text in lower case.
    private static string ReasonOf(Exception failure)
    {
        int number = (failure.InnerException ?? failure).HResult;
        if (number <= 0)
        {
            return failure is FileNotFoundException or DirectoryNotFoundException ? "no such file or directory" : "permission denied";
        }

        string reason = Marshal.GetPInvokeErrorMessage(number);
        return char.ToLowerInvariant(reason[0]) + reason[1..];
    }
}
