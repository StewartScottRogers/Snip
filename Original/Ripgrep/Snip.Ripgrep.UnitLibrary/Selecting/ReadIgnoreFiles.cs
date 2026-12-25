using Snip.Ignore;

namespace Snip.Ripgrep.Selecting;

/// <summary>Reads ignore files, and keeps the paths of those a thread reads during <see cref="Record"/>.</summary>
/// <param name="files">Where they are read.</param>
internal sealed class ReadIgnoreFiles(IIgnoreFileSystem files) : IIgnoreFileSystem
{
    [ThreadStatic]
    private static List<string>? recorded;

    /// <summary>Runs <paramref name="read"/> on this thread and returns the full paths of the files it read, in order.</summary>
    /// <param name="read">What reads files.</param>
    public static IReadOnlyList<string> Record(Action read)
    {
        List<string> paths = [];
        recorded = paths;
        try
        {
            read();
        }
        finally
        {
            recorded = null;
        }

        return paths;
    }

    /// <inheritdoc/>
    public bool Exists(string path) => files.Exists(path);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path) => Note(path, files.ReadFile(path));

    /// <inheritdoc/>
    public byte[]? ReadNamedFile(string path) => Note(path, files.ReadNamedFile(path));

    /// <inheritdoc/>
    public string? FindRealPath(string path) => files.FindRealPath(path);

    private static byte[]? Note(string path, byte[]? content)
    {
        if (content is not null)
        {
            recorded?.Add(path);
        }

        return content;
    }
}
