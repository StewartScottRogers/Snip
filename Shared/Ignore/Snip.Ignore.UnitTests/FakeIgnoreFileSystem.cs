using System.Text;

namespace Snip.Ignore;

/// <summary>Files held in memory. Paths are made full, so a test writes <c>/w/a</c> on every platform.</summary>
internal sealed class FakeIgnoreFileSystem : IIgnoreFileSystem
{
    private readonly Dictionary<string, byte[]> _files = [];
    private readonly Dictionary<string, Exception> _failures = [];
    private readonly HashSet<string> _directories = [];
    private readonly Dictionary<string, string?> _realPaths = [];

    /// <summary>The paths whose real path was asked for.</summary>
    public List<string> Resolved { get; } = [];

    public FakeIgnoreFileSystem File(string path, string content) => File(path, Encoding.UTF8.GetBytes(content));

    public FakeIgnoreFileSystem File(string path, byte[] content)
    {
        _files[Path.GetFullPath(path)] = content;
        return this;
    }

    public FakeIgnoreFileSystem Directory(string path)
    {
        _directories.Add(Path.GetFullPath(path));
        return this;
    }

    public FakeIgnoreFileSystem Unreadable(string path, Exception failure)
    {
        _failures[Path.GetFullPath(path)] = failure;
        return this;
    }

    /// <summary>Gives a path another real one, or none. Every other path is real.</summary>
    public FakeIgnoreFileSystem Leads(string path, string? realPath)
    {
        _realPaths[Path.GetFullPath(path)] = realPath is null ? null : Path.GetFullPath(realPath);
        return this;
    }

    public string? FindRealPath(string path)
    {
        Resolved.Add(path);
        return _realPaths.GetValueOrDefault(path, path);
    }

    public bool Exists(string path) => _files.ContainsKey(Path.GetFullPath(path)) || _directories.Contains(Path.GetFullPath(path));

    public byte[]? ReadFile(string path) => _failures.TryGetValue(Path.GetFullPath(path), out Exception? failure)
        ? throw failure
        : _files.GetValueOrDefault(Path.GetFullPath(path));
}
