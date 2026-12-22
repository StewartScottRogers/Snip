using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// A tree held in memory. Paths are made full from <see cref="Root"/>, so a test writes <c>src/m.cs</c> on every platform.
/// </summary>
internal sealed class ScriptedTree : IWalkFileSystem
{
    /// <summary>The full path of the directory the tree stands in.</summary>
    public static readonly string Root = Path.GetFullPath("/home/t");

    private readonly Dictionary<string, Node> nodes = [];
    private readonly HashSet<string> unlistable = [];
    private readonly HashSet<string> junctions = [];

    public ScriptedTree()
    {
        for (string? directory = Root; directory is not null; directory = Path.GetDirectoryName(directory))
        {
            Add(directory, FileAttributes.Directory, null);
        }
    }

    /// <summary>Called with the full path of each directory listed.</summary>
    public Action<string> OnList { get; set; } = _ => { };

    public ScriptedTree Directories(params string[] paths) => AddAll(paths, FileAttributes.Directory);

    public ScriptedTree Files(params string[] paths) => AddAll(paths, FileAttributes.Normal);

    /// <summary>Adds a symbolic link; the target is read from the link's own directory.</summary>
    public ScriptedTree Link(string path, string target)
    {
        string full = Full(path);
        return Add(full, FileAttributes.ReparsePoint, Path.GetFullPath(target, Path.GetDirectoryName(full)!));
    }

    public ScriptedTree Junction(string path, string target)
    {
        junctions.Add(Full(path));
        Link(path, target);
        nodes[Full(path)] = nodes[Full(path)] with { Attributes = FileAttributes.ReparsePoint | FileAttributes.Directory };
        return this;
    }

    public ScriptedTree Unreadable(string path)
    {
        unlistable.Add(Full(path));
        return Directories(path);
    }

    /// <summary>The system that walks this tree from a directory in it.</summary>
    public FzfWalkerSystem System(string workingDirectory = ".") => new(this, Full(workingDirectory))
    {
        IsJunction = junctions.Contains,
        ReadLinkTarget = path => Find(path).Target is string target ? new DirectoryInfo(target) : null,
    };

    public DirectoryItem Describe(string path)
    {
        string own = ResolveParent(path);
        return ToItem(own, Find(own));
    }

    public FollowedFile Follow(string path)
    {
        Node node = Find(Resolve(path));
        return new FollowedFile(new FileIdentity(1, node.Number), node.Attributes);
    }

    public IEnumerable<DirectoryItem> List(string path)
    {
        OnList(path);
        string directory = Resolve(path);
        if (unlistable.Contains(directory))
        {
            throw new UnauthorizedAccessException("unreadable");
        }

        // Backwards, so that no test passes because the tree happened to be listed in order.
        return nodes.Where(pair => Path.GetDirectoryName(pair.Key) == directory)
            .OrderByDescending(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => ToItem(pair.Key, pair.Value));
    }

    private static string Full(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path, Root));

    private static DirectoryItem ToItem(string path, Node node) => new(Path.GetFileName(path), node.Attributes, node.Target is not null);

    private ScriptedTree AddAll(string[] paths, FileAttributes attributes)
    {
        foreach (string path in paths)
        {
            Add(Full(path), attributes, null);
        }

        return this;
    }

    private ScriptedTree Add(string fullPath, FileAttributes attributes, string? target)
    {
        nodes[fullPath] = new Node(attributes, target, (ulong)nodes.Count);
        return this;
    }

    private Node Find(string path) => nodes.TryGetValue(path, out Node? node) ? node : throw new FileNotFoundException("missing", path);

    private string ResolveParent(string path)
    {
        string trimmed = Path.TrimEndingDirectorySeparator(path);
        return Path.GetDirectoryName(trimmed) is string parent ? Path.Join(Resolve(parent), Path.GetFileName(trimmed)) : trimmed;
    }

    private string Resolve(string path)
    {
        string own = ResolveParent(path);
        return nodes.TryGetValue(own, out Node? node) && node.Target is string target ? Resolve(target) : own;
    }

    private sealed record Node(FileAttributes Attributes, string? Target, ulong Number);
}
