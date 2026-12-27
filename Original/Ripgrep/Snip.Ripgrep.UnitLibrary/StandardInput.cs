using System.Text;

namespace Snip.Ripgrep;

/// <summary>A run's standard input, which only one of the patterns, the list of paths and the search can read.</summary>
/// <param name="reader">The run's input. The bytes under a <see cref="StreamReader"/> are read as they are; any other text is read as UTF-8.</param>
internal sealed class StandardInput(TextReader reader)
{
    /// <summary>Whether something has read it, or is going to.</summary>
    public bool IsConsumed { get; set; }

    /// <summary>Opens its bytes.</summary>
    public Stream Open() =>
        reader is StreamReader { BaseStream: Stream bytes } ? bytes : new Utf8ReaderStream(reader);

    /// <summary>Reads all of it as UTF-8, and marks it as consumed.</summary>
    public string ReadText() => Encoding.UTF8.GetString(ReadBytes());

    /// <summary>Reads all of it as a list of paths, each path's bytes kept, and marks it as consumed.</summary>
    /// <param name="isWindows">Whether the paths are Windows', which are text.</param>
    public string ReadPaths(bool isWindows) => RipgrepPathFiles.PathTextOf(ReadBytes(), isWindows);

    private byte[] ReadBytes()
    {
        IsConsumed = true;
        using MemoryStream bytes = new();
        Open().CopyTo(bytes);
        return bytes.ToArray();
    }
}
