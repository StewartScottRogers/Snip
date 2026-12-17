using System.Text;

using Snip.Ignore;

namespace Snip.Walk;

/// <summary>A tree held in memory. Paths are made full, so a test writes <c>/w/a</c> on every platform.</summary>
internal sealed class FakeFileSystem : IWalkFileSystem, IIgnoreFileSystem
{
    private readonly SortedDictionary<string, Node> _nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Exception> _unlistable = [];
    private readonly HashSet<string> _unfollowable = [];

    /// <summary>Adds a directory, on file system 1 unless told otherwise.</summary>
    public FakeFileSystem Directory(string path, ulong fileSystem = 1) => Add(path, FileAttributes.Directory, null, fileSystem, "");

    public FakeFileSystem File(string path, string content = "", FileAttributes attributes = FileAttributes.Normal) => Add(path, attributes, null, 1, content);

    public FakeFileSystem Link(string path, string target) => Add(path, FileAttributes.ReparsePoint, Path.GetFullPath(target), 1, "");

    /// <summary>Makes listing the directory fail after its entries were read.</summary>
    public FakeFileSystem Unlistable(string path, Exception failure)
    {
        _unlistable[Path.GetFullPath(path)] = failure;
        return this;
    }

    public FakeFileSystem Unfollowable(string path)
    {
        _unfollowable.Add(Path.GetFullPath(path));
        return this;
    }

    public DirectoryItem Describe(string path) => ToItem(path, Find(ResolveParent(path)));

    public FollowedFile Follow(string path)
    {
        string resolved = Resolve(path);
        Node node = _unfollowable.Contains(resolved) ? throw new IOException("unfollowable") : Find(resolved);
        return new FollowedFile(new FileIdentity(node.FileSystem, node.Number), node.Attributes);
    }

    public IEnumerable<DirectoryItem> List(string path)
    {
        string directory = Resolve(path);
        foreach ((string child, Node node) in _nodes.Where(pair => Path.GetDirectoryName(pair.Key) == directory))
        {
            yield return ToItem(child, node);
        }

        if (_unlistable.TryGetValue(directory, out Exception? failure))
        {
            throw failure;
        }
    }

    public bool Exists(string path) => _nodes.ContainsKey(path);

    public byte[]? ReadFile(string path) => _nodes.TryGetValue(path, out Node? node) ? Encoding.UTF8.GetBytes(node.Content) : null;

    private static DirectoryItem ToItem(string path, Node node) => new(Path.GetFileName(path), node.Attributes, node.Target is not null);

    private FakeFileSystem Add(string path, FileAttributes attributes, string? target, ulong fileSystem, string content)
    {
        _nodes[Path.GetFullPath(path)] = new Node(attributes, target, fileSystem, (ulong)_nodes.Count, content);
        return this;
    }

    private Node Find(string path) => _nodes.TryGetValue(path, out Node? node) ? node : throw new FileNotFoundException("missing", path);

    private string ResolveParent(string path) =>
        Path.GetDirectoryName(path) is string parent ? Path.Join(Resolve(parent), Path.GetFileName(path)) : path;

    private string Resolve(string path)
    {
        string resolved = ResolveParent(path);
        return _nodes.TryGetValue(resolved, out Node? node) && node.Target is string target ? Resolve(target) : resolved;
    }

    private sealed record Node(FileAttributes Attributes, string? Target, ulong FileSystem, ulong Number, string Content);
}
