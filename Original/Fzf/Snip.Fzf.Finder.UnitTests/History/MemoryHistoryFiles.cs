using System.Text;

namespace Snip.Fzf.Finder.History;

/// <summary>History files in memory, noting each write; an unwritable one can still be read.</summary>
internal sealed class MemoryHistoryFiles : IFzfHistoryFiles
{
    private readonly Dictionary<string, byte[]> contents = [];

    /// <summary>Gets the paths that refuse to be written.</summary>
    public HashSet<string> Unwritable { get; } = [];

    /// <summary>Gets how often a file was written.</summary>
    public int Writes { get; private set; }

    /// <summary>Gets or sets a file's text, one byte per character.</summary>
    public string this[string path]
    {
        get => Encoding.Latin1.GetString(contents[path]);
        set => contents[path] = Encoding.Latin1.GetBytes(value);
    }

    public bool Has(string path) => contents.ContainsKey(path);

    public byte[]? Read(string path) => contents.GetValueOrDefault(path);

    public void Write(string path, byte[] contents)
    {
        if (Unwritable.Contains(path))
        {
            throw new FzfHistoryException($"permission denied: {path}");
        }

        Writes++;
        this.contents[path] = contents;
    }
}
