using Snip.Csvkit.Sqlite.Writing;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>
/// Files in memory, by full path. Records the calls that change them, in order, and can fail or be disturbed at any call.
/// </summary>
internal sealed class MemorySqliteFileStore : ISqliteFileStore
{
    /// <summary>The files.</summary>
    internal Dictionary<string, byte[]> Files { get; } = [];

    /// <summary>The calls that changed something, with a temporary file's name as <c>TEMP</c>.</summary>
    internal List<string> Changes { get; } = [];

    /// <summary>Runs before the named method does its work, such as to throw or to change a file.</summary>
    internal Dictionary<string, Action> Before { get; } = [];

    /// <summary>Every path but the ones given: what a failed save must not leave.</summary>
    internal string[] PathsExcept(params string[] paths) => [.. Files.Keys.Except(paths)];

    public string ResolvePath(string path)
    {
        Announce(nameof(ResolvePath));
        return "/db/" + path;
    }

    public Stream? OpenRead(string path)
    {
        Announce(nameof(OpenRead));
        return Files.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes, writable: false) : null;
    }

    public Stream? OpenToReplace(string path)
    {
        Announce(nameof(OpenToReplace));
        return Files.TryGetValue(path, out byte[]? bytes) ? new MemoryStream(bytes, writable: false) : null;
    }

    public Stream CreateNew(string path)
    {
        Announce(nameof(CreateNew));
        Files.Add(path, []);
        Changes.Add($"create {Shown(path)}");
        return new KeptStream(bytes => Files[path] = bytes);
    }

    public void CopyAccess(string source, string target)
    {
        Announce(nameof(CopyAccess));
        Changes.Add($"copy access {Shown(source)} {Shown(target)}");
    }

    public void FlushToDisk(Stream file)
    {
        Announce(nameof(FlushToDisk));
        Changes.Add($"flush {(file.Length > 0 ? "content" : "nothing")}");
    }

    public void Move(string source, string target, bool replaceExisting)
    {
        Announce(nameof(Move));
        if (!replaceExisting && Files.ContainsKey(target))
        {
            throw new IOException("the file exists");
        }

        Files.Remove(source, out byte[]? bytes);
        Files[target] = bytes!;
        Changes.Add($"move {Shown(source)} {Shown(target)}{(replaceExisting ? " replacing it" : string.Empty)}");
    }

    public void Delete(string path)
    {
        Announce(nameof(Delete));
        Files.Remove(path);
        Changes.Add($"delete {Shown(path)}");
    }

    private void Announce(string method) => Before.GetValueOrDefault(method)?.Invoke();

    private static string Shown(string path) => path.EndsWith(".tmp", StringComparison.Ordinal) ? "TEMP" : path;

    /// <summary>A file being written, whose bytes are kept when it is closed.</summary>
    private sealed class KeptStream(Action<byte[]> keep) : MemoryStream
    {
        protected override void Dispose(bool disposing)
        {
            keep(ToArray());
            base.Dispose(disposing);
        }
    }
}
