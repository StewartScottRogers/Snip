using Snip.Bat.Decorations.Changes;

namespace Snip.Bat.Decorations.Tests.Changes;

/// <summary>An in-memory file system for the Git readers: files by full path, directories implied by them.</summary>
internal sealed class FakeGitRepositoryFiles : IGitRepositoryFiles
{
    private readonly Dictionary<string, byte[]> files = new(StringComparer.Ordinal);
    private readonly HashSet<string> directories = new(StringComparer.Ordinal);

    public void Add(string path, byte[] bytes) => files[path] = bytes;

    public void AddDirectory(string path) => directories.Add(path);

    public bool FileExists(string path) => files.ContainsKey(path);

    public bool DirectoryExists(string path) =>
        directories.Contains(path) || files.Keys.Any(file => file.StartsWith(path + Path.DirectorySeparatorChar, StringComparison.Ordinal));

    public byte[] ReadAllBytes(string path) =>
        files.TryGetValue(path, out byte[]? bytes) ? bytes : throw new FileNotFoundException("Not in the fake file system.", path);

    public IReadOnlyList<string> FilesWithExtension(string directory, string extension) =>
        [.. files.Keys.Where(file => Path.GetDirectoryName(file) == directory && file.EndsWith(extension, StringComparison.Ordinal)).Order(StringComparer.Ordinal)];
}
