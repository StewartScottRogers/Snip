namespace Snip.Gdu.Scanner.Archives;

/// <summary>
/// The tree gdu shows for one archive: what it holds, at the sizes the archive tells, below a directory that counts as
/// the file the archive is. Paths inside exist only for display; nothing is ever extracted.
/// </summary>
internal sealed class ArchiveTree
{
    /// <summary>The flag gdu marks a zip or jar file with, and every directory in one.</summary>
    public const char ZipFlag = 'Z';

    /// <summary>The flag gdu marks a tar file with, and every directory in one.</summary>
    public const char TarFlag = 'T';

    private readonly DiskFile _archive;
    private readonly char _flag;
    private readonly char _directorySeparator;
    private readonly ArchiveLimits _limits;
    private readonly DiskDirectory _root;
    private readonly Dictionary<string, DiskDirectory> _directories;
    private long _entries;
    private long _pathCharacters;
    private long _apparentSize;
    private long _diskUsage;

    /// <summary>Starts the tree of an archive holding nothing yet.</summary>
    /// <param name="archive">The archive as the file it was scanned as.</param>
    /// <param name="flag"><see cref="ZipFlag"/> or <see cref="TarFlag"/>.</param>
    /// <param name="directorySeparator">What separates the names of a directory's path.</param>
    /// <param name="limits">What the archive may ask for.</param>
    public ArchiveTree(DiskFile archive, char flag, char directorySeparator, ArchiveLimits limits)
    {
        _archive = archive;
        _flag = flag;
        _directorySeparator = directorySeparator;
        _limits = limits;
        _root = NewDirectory(archive.Name, archive.FullPath);
        _directories = new Dictionary<string, DiskDirectory>(StringComparer.Ordinal) { [string.Empty] = _root };
    }

    /// <summary>Counts an entry read from the archive, whether it is shown or not.</summary>
    /// <exception cref="UnreadableArchiveException">The archive holds too many.</exception>
    public void CountEntry()
    {
        _entries++;
        ThrowIf(_entries > _limits.Entries, "it has too many entries to browse");
    }

    /// <summary>Adds a file, and the directories it lies in.</summary>
    /// <param name="names">The names of its path inside the archive, its own last; at least one.</param>
    /// <param name="apparentSize">Its size when extracted.</param>
    /// <param name="diskUsage">What it takes in the archive.</param>
    /// <param name="modificationTime">Its modification time.</param>
    /// <exception cref="UnreadableArchiveException">The archive asks for more than it may, or for a size no file has.</exception>
    public void AddFile(string[] names, long apparentSize, long diskUsage, DateTimeOffset modificationTime)
    {
        CountSizes(apparentSize, diskUsage);
        DiskDirectory parent = EnsureDirectory(names[..^1]);

        // gdu joins a file's path inside its archive with / on every platform, and a directory's as the platform does.
        string path = $"{_archive.FullPath}/{string.Join('/', names)}";
        CountPath(path);
        parent.Add(new DiskFile(names[^1], new ScanEntry(names[^1], path, ScanEntryKind.RegularFile, apparentSize, diskUsage, modificationTime)));
    }

    /// <summary>Adds a directory, and those it lies in, unless it is there. A new one takes the archive's modification time.</summary>
    /// <param name="names">The names of its path inside the archive; none for the archive itself.</param>
    /// <returns>The directory.</returns>
    /// <exception cref="UnreadableArchiveException">The archive asks for more than it may.</exception>
    public DiskDirectory EnsureDirectory(string[] names)
    {
        if (_directories.TryGetValue(string.Join('/', names), out DiskDirectory? known))
        {
            return known;
        }

        ThrowIf(names.Length > _limits.Levels, "it nests directories too deeply to browse");
        DiskDirectory directory = _root;
        string key = string.Empty;
        foreach (string name in names)
        {
            key = key.Length == 0 ? name : $"{key}/{name}";
            directory = EnsureChild(directory, name, key);
        }

        return directory;
    }

    /// <summary>
    /// Adds up what the directories in the archive hold, and gives the archive's own directory the size, disk usage and
    /// modification time of the archive file, so that browsing it changes no total above it (gdu's <c>finishArchive</c>).
    /// </summary>
    /// <returns>The directory that stands for the archive.</returns>
    public DiskDirectory Finish()
    {
        DiskUsageTotals.Compute(_root, filteringFiles: false);
        _root.ApparentSize = _archive.ApparentSize;
        _root.DiskUsage = _archive.DiskUsage;
        _root.ModificationTime = _archive.ModificationTime;
        _root.KeepsTotals = true;
        return _root;
    }

    private DiskDirectory EnsureChild(DiskDirectory parent, string name, string key)
    {
        if (_directories.TryGetValue(key, out DiskDirectory? known))
        {
            return known;
        }

        DiskDirectory created = NewDirectory(name, parent.FullPath + _directorySeparator + name);
        CountPath(created.FullPath);
        parent.Add(created);
        _directories.Add(key, created);
        return created;
    }

    private DiskDirectory NewDirectory(string name, string path) =>
        new(name, new ScanEntry(name, path, ScanEntryKind.Directory, 0, 0, _archive.ModificationTime)) { Flag = _flag };

    private void CountPath(string path)
    {
        _pathCharacters += path.Length + ArchiveLimits.CharactersPerItem;
        ThrowIf(_pathCharacters > _limits.PathCharacters, "its paths are too long to browse");
    }

    // No total inside the archive may overflow: gdu's would, and show a negative size.
    private void CountSizes(long apparentSize, long diskUsage)
    {
        ThrowIf(apparentSize < 0 || diskUsage < 0, "an entry has a negative size");
        _apparentSize += apparentSize;
        _diskUsage += diskUsage;
        ThrowIf(_apparentSize < 0 || _diskUsage < 0, "its entries are too large to add up");
    }

    private static void ThrowIf(bool refused, string reason)
    {
        if (refused)
        {
            throw new UnreadableArchiveException(reason);
        }
    }
}
