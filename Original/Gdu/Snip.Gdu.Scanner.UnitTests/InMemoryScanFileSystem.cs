namespace Snip.Gdu.Scanner;

/// <summary>A hand-written fake of the scan's file-system seam: '/'-separated paths, current directory /work.</summary>
internal sealed class InMemoryScanFileSystem(bool windows = false) : IScanFileSystem
{
    public static readonly DateTimeOffset Epoch = new(2020, 5, 5, 0, 0, 0, TimeSpan.Zero);

    private readonly Dictionary<string, ScanEntry> _entries = new(StringComparer.Ordinal) { ["/"] = Directory("/") };
    private readonly Dictionary<string, string> _unreadable = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _links = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> _contents = new(StringComparer.Ordinal);

    public bool IsWindows { get; } = windows;

    public char DirectorySeparator => '/';

    public List<string> MountPoints { get; } = [];

    public string GetFullPath(string path)
    {
        List<string> names = [];
        foreach (string name in (path.StartsWith('/') ? path : "/work/" + path).Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (name == "..")
            {
                names.RemoveAt(names.Count - 1);
            }
            else if (name != ".")
            {
                names.Add(name);
            }
        }

        return "/" + string.Join('/', names);
    }

    public ScanEntry? GetEntry(string fullPath) => _entries.GetValueOrDefault(fullPath);

    public ScanEntry? GetLinkTarget(string fullPath) =>
        _links.ContainsKey(fullPath) && FinalTargetOf(fullPath, 0) is { } target ? GetEntry(target) : null;

    public string? ReadLinkText(string fullPath) => _links.GetValueOrDefault(fullPath);

    public IReadOnlyList<ScanEntry> ReadDirectory(string fullPath)
    {
        if (_unreadable.TryGetValue(fullPath, out string? reason))
        {
            throw new DirectoryReadException(reason) { EntriesRead = EntriesOf(fullPath) };
        }

        return EntriesOf(fullPath);
    }

    private ScanEntry[] EntriesOf(string fullPath)
    {
        string prefix = fullPath == "/" ? "/" : fullPath + "/";
        return [.. _entries.Values.Where(entry => entry.FullPath.StartsWith(prefix, StringComparison.Ordinal) && entry.FullPath.LastIndexOf('/') == prefix.Length - 1 && entry.FullPath != "/").Reverse()];
    }

    public Stream OpenFile(string fullPath) => new MemoryStream(_contents.GetValueOrDefault(fullPath) ?? throw new FileNotFoundException(fullPath), writable: false);

    public IReadOnlyList<string> GetMountPoints() => MountPoints;

    public Dictionary<string, ulong> MountedDevices { get; } = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, ulong> GetMountedDeviceNumbers() => MountedDevices;

    public InMemoryScanFileSystem OnDevice(string fullPath, ulong device)
    {
        _entries[fullPath] = _entries[fullPath] with { Device = device };
        return this;
    }

    public InMemoryScanFileSystem AddDirectory(string fullPath, long ownSize = 0, DateTimeOffset? modified = null)
    {
        _entries[fullPath] = Directory(fullPath) with { ApparentSize = ownSize, DiskUsage = ownSize, ModificationTime = modified ?? Epoch };
        return this;
    }

    public InMemoryScanFileSystem AddFile(string fullPath, byte[] content)
    {
        _contents[fullPath] = content;
        return AddFile(fullPath, content.Length);
    }

    public InMemoryScanFileSystem AddFile(string fullPath, long size, DateTimeOffset? modified = null, ScanEntryKind kind = ScanEntryKind.RegularFile, ulong? inode = null, long links = 1)
    {
        _entries[fullPath] = new ScanEntry(NameOf(fullPath), fullPath, kind, size, size * 2, modified ?? Epoch) { Inode = inode, Device = inode is null ? null : 7, LinkCount = links };
        return this;
    }

    /// <summary>Adds a named pipe, socket or device, which cannot be listed.</summary>
    public InMemoryScanFileSystem AddPipeSocketOrDevice(string fullPath, ScanEntryKind kind = ScanEntryKind.RegularFile)
    {
        _entries[fullPath] = new ScanEntry(NameOf(fullPath), fullPath, kind, 0, 0, Epoch) { IsPipeSocketOrDevice = true };
        return MakeUnreadable(fullPath, "not a directory");
    }

    public InMemoryScanFileSystem AddLink(string fullPath, string target)
    {
        _links[fullPath] = target;
        return AddFile(fullPath, target.Length, kind: ScanEntryKind.SymbolicLink);
    }

    public InMemoryScanFileSystem MakeUnreadable(string fullPath, string reason)
    {
        _unreadable[fullPath] = reason;
        return this;
    }

    public InMemoryScanFileSystem RefuseStatus(string fullPath, string reason)
    {
        _entries[fullPath] = _entries[fullPath] with { StatusRefusal = reason };
        return this;
    }

    private string? FinalTargetOf(string fullPath, int links) =>
        links > 255 ? null
        : _links.TryGetValue(fullPath, out string? text) ? FinalTargetOf(GetFullPath(text.StartsWith('/') ? text : fullPath + "/../" + text), links + 1)
        : fullPath;

    private static string NameOf(string fullPath) => fullPath[(fullPath.LastIndexOf('/') + 1)..];

    private static ScanEntry Directory(string fullPath) =>
        new(NameOf(fullPath), fullPath, ScanEntryKind.Directory, 0, 0, Epoch);
}
