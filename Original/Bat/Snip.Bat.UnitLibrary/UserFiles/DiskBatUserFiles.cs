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

    /// <inheritdoc/>
    public bool IsLink(string path)
    {
        bool isLink = false;
        _ = Try(() => isLink = new FileInfo(path).LinkTarget is not null);
        return isLink;
    }

    /// <inheritdoc/>
    public BatFileContents ReadStart(string path, int most)
    {
        byte[]? bytes = null;
        string? error = Try(path, () =>
        {
            using FileStream file = File.OpenRead(path);
            byte[] start = new byte[Math.Min(file.Length, most)];
            bytes = start[..file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false)];
        });
        return new BatFileContents(bytes, error);
    }

    /// <inheritdoc/>
    public BatSourceFiles FindBelow(string directory, string extension, StringComparison comparison, bool inNameOrder)
    {
        if (!Directory.Exists(directory))
        {
            return new BatSourceFiles(directory, File.Exists(directory), [], null);
        }

        IReadOnlyList<string> paths = [];
        string? error;
        try
        {
            error = Try(() => paths = new SourceFileSearch(extension, comparison, inNameOrder).In(directory));
        }
        catch (InvalidDataException tooMuch)
        {
            error = tooMuch.Message;
        }

        return new BatSourceFiles(directory, true, paths, error is null ? null : $"{directory}: {error}");
    }

    /// <inheritdoc/>
    public string? WriteNew(string path, byte[] contents) => Try(path, () =>
    {
        SideEffectGate.ThrowIfFileWriteRefused(path);
        WriteWhole(File.Open(path, FileMode.CreateNew, FileAccess.Write), contents, path);
    });

    /// <inheritdoc/>
    public string? MoveOver(string path, string replaced) => Try(replaced, () =>
    {
        SideEffectGate.ThrowIfFileWriteRefused(replaced);
        File.Move(path, replaced, overwrite: true);
    });

    /// <summary>Writes a new file and closes it.</summary>
    /// <param name="file">The file.</param>
    /// <param name="contents">Its bytes.</param>
    /// <param name="path">Its path, deleted when it could not be written whole.</param>
    internal static void WriteWhole(Stream file, byte[] contents, string path)
    {
        try
        {
            using (file)
            {
                file.Write(contents);
            }
        }
        catch (IOException)
        {
            File.Delete(path);
            throw;
        }
    }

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
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) // The last for a NUL in a path.
        {
            return SystemErrorText.Of(error, windows);
        }
    }
}
