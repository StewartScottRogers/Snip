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

    private string? Change(string change, string path)
    {
        Changes.Add(change);
        return Errors.GetValueOrDefault(path);
    }
}
