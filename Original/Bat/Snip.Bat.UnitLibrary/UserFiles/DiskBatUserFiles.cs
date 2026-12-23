using Snip.SideEffects;

namespace Snip.Bat.UserFiles;

/// <summary>bat's config file and cache directory on the real disk. Everything that changes the disk asks
/// <see cref="SideEffectGate"/> first (ADR-0213).</summary>
/// <param name="windows">Whether to give Windows' error texts rather than those of Linux and macOS.</param>
internal sealed class DiskBatUserFiles(bool windows) : IBatUserFiles
{
    private const string UnixDirectoryError = "Is a directory (os error 21)";

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public bool IsFile(string path) => File.Exists(path);

    /// <inheritdoc/>
    public BatFileContents Read(string path)
    {
        byte[]? bytes = null;
        string? error = Try(path, () => bytes = File.ReadAllBytes(path));
        return new BatFileContents(bytes, error);
    }

    /// <inheritdoc/>
    public BatDirectoryContents List(string path)
    {
        if (File.Exists(path))
        {
            return new BatDirectoryContents([], windows ? "The directory name is invalid. (os error 267)" : "Not a directory (os error 20)");
        }

        BatDirectoryEntry[] entries = [];
        string? error = Try(() => entries = [.. new DirectoryInfo(path).EnumerateFileSystemInfos().Select(entry => Describe(entry, isLink: entry.LinkTarget is not null))]);
        return new BatDirectoryContents(entries, error);
    }

    /// <inheritdoc/>
    public string? CreateDirectory(string path)
    {
        if (path.Length == 0 || Directory.Exists(path))
        {
            return null;
        }

        return !windows && File.Exists(path) ? "File exists (os error 17)" : Try(() =>
        {
            SideEffectGate.ThrowIfFileWriteRefused(path);
            _ = Directory.CreateDirectory(path);
        });
    }

    /// <inheritdoc/>
    public string? Write(string path, string text) => Try(path, () =>
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        File.WriteAllText(path, text);
    });

    /// <inheritdoc/>
    public string? DeleteFile(string path) => Try(path, () =>
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        FileInfo file = new(path);
        if (windows && file.IsReadOnly)
        {
            file.IsReadOnly = false; // Rust deletes a read-only file there too, where .NET refuses.
        }

        file.Delete();
    });

    /// <summary>Describes an entry as Rust sees it, which does not follow a link.</summary>
    /// <param name="entry">The entry.</param>
    /// <param name="isLink">Whether it is a symbolic link.</param>
    /// <returns>Its name, and its size or kind unless it is a link.</returns>
    internal static BatDirectoryEntry Describe(FileSystemInfo entry, bool isLink) => isLink
        ? new BatDirectoryEntry(entry.Name, null, false)
        : new BatDirectoryEntry(entry.Name, (entry as FileInfo)?.Length, entry is DirectoryInfo);

    // .NET reports a directory met where a file is needed as refused access, which is Windows' own answer only.
    private string? Try(string filePath, Action access) =>
        !windows && Directory.Exists(filePath) ? UnixDirectoryError : Try(access);

    private string? Try(Action access)
    {
        try
        {
            access();
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return SystemErrorText.Of(error, windows);
        }
    }
}
