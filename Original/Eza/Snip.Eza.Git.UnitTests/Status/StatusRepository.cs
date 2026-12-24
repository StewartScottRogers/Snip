using System.Buffers.Binary;
using System.Text;
using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Status;
using Snip.Eza.Git.UnitTests.Objects;

namespace Snip.Eza.Git.UnitTests.Status;

/// <summary>
/// A repository written by hand for the status tests: HEAD's files, the index's entries and the working tree's files,
/// each given separately. An index entry records the working tree file's size and time when the file holds the
/// entry's content, as git leaves it after a checkout.
/// </summary>
internal sealed class StatusRepository : IDisposable
{
    private const string RegularMode = "100644";
    private readonly TemporaryGitRepository _repository = new();
    private readonly List<(string Path, string Mode, string Id)> _headFiles = [];
    private readonly List<(string Path, string Mode, string Content, int Stage, bool StaleStat)> _indexEntries = [];
    private readonly HashSet<string> _assumedUnchanged = new(StringComparer.Ordinal);
    private readonly SortedDictionary<string, string> _submodules = new(StringComparer.Ordinal);

    public string Root => _repository.Root;

    public TemporaryGitRepository Repository => _repository;

    public GitUserFiles UserFiles { get; set; } = GitUserFiles.None;

    public StatusRepository Head(string path, string content, string mode = RegularMode)
    {
        _headFiles.Add((path, mode, GitObjectHasher.HashBlob(Encoding.UTF8.GetBytes(content))));
        return this;
    }

    public StatusRepository Index(string path, string content, string mode = RegularMode, int stage = 0, bool staleStat = false)
    {
        _indexEntries.RemoveAll(entry => entry.Path == path && entry.Stage == stage);
        _indexEntries.Add((path, mode, content, stage, staleStat));
        return this;
    }

    /// <summary>Marks an index entry as git update-index --assume-unchanged does.</summary>
    public StatusRepository AssumeUnchanged(string path)
    {
        _assumedUnchanged.Add(path);
        return this;
    }

    /// <summary>A submodule in both HEAD and the index at a commit.</summary>
    public StatusRepository Submodule(string path, string commitId)
    {
        _headFiles.RemoveAll(file => file.Path == path);
        _submodules[path] = commitId;
        _headFiles.Add((path, "160000", commitId));
        return this;
    }

    public StatusRepository Disk(string path, string content)
    {
        _repository.WriteFile(path, content);
        return this;
    }

    public StatusRepository GitFile(string path, string content)
    {
        _repository.WriteGitFile(path, content);
        return this;
    }

    /// <summary>A file committed, staged and checked out unchanged.</summary>
    public StatusRepository Tracked(string path, string content = "base\n") => Disk(path, content).Head(path, content).Index(path, content);

    public GitRepositoryStatus Open()
    {
        Directory.CreateDirectory(Path.Combine(_repository.GitDirectory, "refs"));
        _repository.WriteGitFile("HEAD", "ref: refs/heads/main\n");
        if (_headFiles.Count > 0)
        {
            string tree = WriteTree(_headFiles);
            string commit = _repository.WriteLoose(GitObjectType.Commit, Encoding.ASCII.GetBytes($"tree {tree}\n\nmessage\n"));
            _repository.WriteGitFile(Path.Combine("refs", "heads", "main"), commit + "\n");
        }

        File.WriteAllBytes(Path.Combine(_repository.GitDirectory, "index"), IndexBytes());
        return GitRepositoryStatus.Open(_repository.Location, UserFiles);
    }

    public string Text(GitRepositoryStatus status, string path, bool isDirectory = false) =>
        status.StatusOf(Path.Join(Root, path), isDirectory).Text;

    public void Dispose() => _repository.Dispose();

    private static byte[] Entry(string root, (string Path, string Mode, string Content, int Stage, bool StaleStat) entry)
    {
        byte[] content = Encoding.UTF8.GetBytes(entry.Content);
        byte[] path = Encoding.UTF8.GetBytes(entry.Path);
        byte[] header = new byte[62];
        FileInfo file = new(Path.Combine(root, entry.Path));
        if (!entry.StaleStat && file.Exists && file.LinkTarget is null && File.ReadAllBytes(file.FullName).AsSpan().SequenceEqual(content))
        {
            long ticks = file.LastWriteTimeUtc.Ticks - DateTime.UnixEpoch.Ticks;
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), (uint)(ticks / TimeSpan.TicksPerSecond));
            BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(12), (uint)(ticks % TimeSpan.TicksPerSecond * 100));
        }

        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(24), Convert.ToUInt32(entry.Mode, 8));
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(36), (uint)content.Length);
        Convert.FromHexString(GitObjectHasher.HashBlob(content)).CopyTo(header, 40);
        BinaryPrimitives.WriteUInt16BigEndian(header.AsSpan(60), (ushort)((entry.Stage << 12) | path.Length));
        int length = (header.Length + path.Length + 8) & ~7;
        byte[] bytes = new byte[length];
        header.CopyTo(bytes, 0);
        path.CopyTo(bytes, header.Length);
        return bytes;
    }

    private static byte[] SubmoduleEntry(KeyValuePair<string, string> submodule)
    {
        byte[] entry = Entry(string.Empty, (submodule.Key, "160000", string.Empty, 0, true));
        Convert.FromHexString(submodule.Value).CopyTo(entry, 40);
        return entry;
    }

    private byte[] FlaggedEntry((string Path, string Mode, string Content, int Stage, bool StaleStat) entry)
    {
        byte[] bytes = Entry(Root, entry);
        bytes[60] |= (byte)(_assumedUnchanged.Contains(entry.Path) ? 0x80 : 0);
        return bytes;
    }

    private byte[] IndexBytes()
    {
        byte[] header = new byte[12];
        "DIRC"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), 2);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(8), (uint)(_indexEntries.Count + _submodules.Count));
        return [.. header, .. _indexEntries.SelectMany(FlaggedEntry), .. _submodules.SelectMany(SubmoduleEntry), .. new byte[20]];
    }

    private string WriteTree(IEnumerable<(string Path, string Mode, string Id)> files)
    {
        List<byte> content = [];
        foreach (IGrouping<string, (string Path, string Mode, string Id)> group in files.GroupBy(file => file.Path.Split('/')[0]))
        {
            (string path, string mode, string id) = group.First();
            content.AddRange(path.Contains('/')
                ? TemporaryGitRepository.TreeEntry("40000", group.Key, WriteTree(group.Select(file => (file.Path[(group.Key.Length + 1)..], file.Mode, file.Id))))
                : TemporaryGitRepository.TreeEntry(mode, path, id));
        }

        return _repository.WriteLoose(GitObjectType.Tree, [.. content]);
    }
}
