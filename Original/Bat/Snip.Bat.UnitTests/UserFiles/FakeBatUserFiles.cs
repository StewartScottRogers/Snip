using System.Text;

namespace Snip.Bat.UserFiles;

/// <summary>The config file and cache directory in memory. A path in <see cref="Errors"/> fails with that text whatever is done to it.</summary>
internal sealed class FakeBatUserFiles : IBatUserFiles
{
    public Dictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, BatDirectoryEntry[]> Directories { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Errors { get; } = new(StringComparer.Ordinal);

    /// <summary>What was changed, in order.</summary>
    public List<string> Changes { get; } = [];

    public bool Exists(string path) => IsFile(path) || Directories.ContainsKey(path) || Errors.ContainsKey(path);

    public bool IsFile(string path) => Files.ContainsKey(path);

    public BatFileContents Read(string path) => Files.TryGetValue(path, out byte[]? bytes)
        ? new BatFileContents(bytes, null)
        : new BatFileContents(null, Errors.GetValueOrDefault(path, "No such file or directory (os error 2)"));

    public BatDirectoryContents List(string path) => new(Directories.GetValueOrDefault(path, []), Errors.GetValueOrDefault(path));

    public string? CreateDirectory(string path) => Change("create " + path, path);

    public string? Write(string path, string text)
    {
        string? error = Change("write " + path, path);
        if (error is null)
        {
            Files[path] = Encoding.UTF8.GetBytes(text);
        }

        return error;
    }

    public string? DeleteFile(string path)
    {
        string? error = Change("delete " + path, path);
        if (error is null)
        {
            _ = Files.Remove(path);
        }

        return error;
    }

    public bool IsLink(string path) => false;

    public BatFileContents ReadStart(string path, int most) => Read(path) is { Bytes: byte[] bytes } ? new BatFileContents(bytes[..Math.Min(bytes.Length, most)], null) : Read(path);

    /// <summary>The disk's own order is that in which <see cref="Files"/> was filled.</summary>
    public BatSourceFiles FindBelow(string directory, string extension, StringComparison comparison, bool inNameOrder)
    {
        IEnumerable<string> found = Files.Keys.Where(path => path.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal) && path.EndsWith(extension, comparison));
        string[] paths = [.. inNameOrder ? found.Order(StringComparer.Ordinal) : found];
        return new BatSourceFiles(directory, paths.Length > 0, paths, null);
    }

    public string? WriteNew(string path, byte[] contents)
    {
        string? error = Change("write " + path, path);
        if (error is null)
        {
            Files.Add(path, contents);
        }

        return error;
    }

    public string? MoveOver(string path, string replaced)
    {
        string? error = Change("move " + replaced, replaced);
        if (error is null && Files.Remove(path, out byte[]? contents))
        {
            Files[replaced] = contents;
        }

        return error;
    }

    private string? Change(string change, string path)
    {
        Changes.Add(change);
        return Errors.GetValueOrDefault(path);
    }
}
