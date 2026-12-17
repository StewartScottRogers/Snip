using System.Text;

namespace Snip.Conformance;

/// <summary>
/// Describes a directory tree of files with exact names, contents, sizes and timestamps, and writes it to
/// disk as often as asked, so two programs can each run on an identical copy.
/// </summary>
/// <remarks>
/// Paths are relative to the tree's root and use <c>/</c> on every platform. Parent directories need not
/// be added: they are created with <see cref="DefaultTimestamp" /> unless added with another.
/// </remarks>
public sealed class FixtureTreeBuilder
{
    private const byte FillerByte = (byte)'x';

    private readonly Dictionary<string, DateTime> directories = new(StringComparer.Ordinal) { [string.Empty] = DefaultTimestamp.UtcDateTime };

    private readonly Dictionary<string, FixtureFile> files = new(StringComparer.Ordinal);

    /// <summary>Gets the timestamp of every entry added without one: 2024-01-02 03:04:05 UTC.</summary>
    public static DateTimeOffset DefaultTimestamp { get; } = new(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <summary>Adds a directory, or sets the timestamp of one already added.</summary>
    /// <param name="path">The directory's path, relative to the root.</param>
    /// <param name="timestamp">Its timestamp; <see cref="DefaultTimestamp" /> when null.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">The path is rooted, or has an empty, <c>.</c> or <c>..</c> segment.</exception>
    public FixtureTreeBuilder AddDirectory(string path, DateTimeOffset? timestamp = null)
    {
        AddParentDirectories(path);
        directories[path] = UtcOrDefault(timestamp);
        return this;
    }

    /// <summary>Adds a file holding exactly the given bytes.</summary>
    /// <param name="path">The file's path, relative to the root.</param>
    /// <param name="content">The file's bytes.</param>
    /// <param name="timestamp">Its timestamp; <see cref="DefaultTimestamp" /> when null.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">
    /// The path is rooted, has an empty, <c>.</c> or <c>..</c> segment, or names a file already added.
    /// </exception>
    public FixtureTreeBuilder AddFile(string path, byte[] content, DateTimeOffset? timestamp = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        AddParentDirectories(path);
        files.Add(path, new FixtureFile(content, UtcOrDefault(timestamp)));
        return this;
    }

    /// <summary>Adds a file holding the given text as UTF-8 with no byte order mark and its line endings unchanged.</summary>
    /// <inheritdoc cref="AddFile(string, byte[], DateTimeOffset?)" />
    public FixtureTreeBuilder AddFile(string path, string content, DateTimeOffset? timestamp = null) =>
        AddFile(path, Encoding.UTF8.GetBytes(content), timestamp);

    /// <summary>Adds a file of exactly the given size, every byte an <c>x</c> written to disk, so it is never sparse.</summary>
    /// <param name="path">The file's path, relative to the root.</param>
    /// <param name="size">The file's size in bytes.</param>
    /// <param name="timestamp">Its timestamp; <see cref="DefaultTimestamp" /> when null.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size is negative.</exception>
    /// <exception cref="ArgumentException">
    /// The path is rooted, has an empty, <c>.</c> or <c>..</c> segment, or names a file already added.
    /// </exception>
    public FixtureTreeBuilder AddFileOfSize(string path, int size, DateTimeOffset? timestamp = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(size);
        byte[] content = new byte[size];
        Array.Fill(content, FillerByte);
        return AddFile(path, content, timestamp);
    }

    /// <summary>Writes the tree to a directory that does not exist yet.</summary>
    /// <param name="rootPath">The directory to create as the tree's root.</param>
    /// <returns>The tree on disk; disposing it deletes it.</returns>
    /// <exception cref="IOException">
    /// Something already exists at <paramref name="rootPath" />, or two entries clash on this file system (as
    /// <c>a</c> and <c>A</c> do where names ignore case). Nothing this call wrote is left behind.
    /// </exception>
    public FixtureTree WriteTo(string rootPath)
    {
        string fullRootPath = Path.GetFullPath(rootPath);
        if (Path.Exists(fullRootPath))
        {
            throw new IOException($"The fixture root '{fullRootPath}' already exists.");
        }

        Directory.CreateDirectory(fullRootPath);
        FixtureTree tree = new(fullRootPath);
        try
        {
            WriteEntries(fullRootPath);
            return tree;
        }
        catch
        {
            tree.Dispose();
            throw;
        }
    }

    private static DateTime UtcOrDefault(DateTimeOffset? timestamp) => (timestamp ?? DefaultTimestamp).UtcDateTime;

    // Creation time goes first: where a file system keeps none, .NET sets the last write time instead.
    private static void SetTimestamps(FileSystemInfo entry, DateTime timestamp)
    {
        entry.CreationTimeUtc = timestamp;
        entry.LastAccessTimeUtc = timestamp;
        entry.LastWriteTimeUtc = timestamp;
    }

    private static void ThrowIfNotInsideRoot(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string[] segments = path.Split('/', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(path) || segments.Any(segment => segment is "" or "." or ".."))
        {
            throw new ArgumentException($"'{path}' is not a plain path relative to the fixture root.", nameof(path));
        }
    }

    private void AddParentDirectories(string path)
    {
        ThrowIfNotInsideRoot(path);
        for (int slash = path.LastIndexOf('/'); slash > 0; slash = path.LastIndexOf('/', slash - 1))
        {
            directories.TryAdd(path[..slash], DefaultTimestamp.UtcDateTime);
        }
    }

    // Directories are stamped last, because creating an entry changes its parent's last write time.
    private void WriteEntries(string rootPath)
    {
        foreach (string path in directories.Keys)
        {
            Directory.CreateDirectory(Path.Combine(rootPath, path));
        }

        foreach ((string path, FixtureFile file) in files)
        {
            FileInfo info = new(Path.Combine(rootPath, path));
            using (FileStream stream = info.Open(FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(file.Content);
            }

            SetTimestamps(info, file.Timestamp);
        }

        foreach ((string path, DateTime timestamp) in directories)
        {
            SetTimestamps(new DirectoryInfo(Path.Combine(rootPath, path)), timestamp);
        }
    }

    private sealed record FixtureFile(byte[] Content, DateTime Timestamp);
}
