using System.Collections.Concurrent;
using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Placeholder files that are only names and texts.</summary>
internal sealed class MemoryTemporaryFiles : IFzfTemporaryFileStore
{
    private readonly ConcurrentDictionary<string, string> kept = new();
    private int written;

    /// <summary>Gets the files not yet deleted.</summary>
    public IReadOnlyCollection<string> Kept => [.. kept.Keys];

    /// <summary>Gets how many files were ever written.</summary>
    public int Written => written;

    public string TextOf(string path) => kept[path];

    public string Create(string content)
    {
        string path = $"/tmp/fzf-{Interlocked.Increment(ref written)}";
        kept[path] = content;
        return path;
    }

    public void Delete(string path) => kept.TryRemove(path, out _);
}
