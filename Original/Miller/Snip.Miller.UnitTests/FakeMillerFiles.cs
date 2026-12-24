using System.Text;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Options;

namespace Snip.Miller;

/// <summary>
/// Files in a dictionary, with mlr 6.24.0's Windows texts for a missing one. Writers opened for redirects keep what
/// was written under their path when disposed; a path under <c>nodir/</c> cannot be opened for writing.
/// </summary>
internal sealed class FakeMillerFiles : IMillerFiles
{
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets inputs that are no text, or that a test watches while they are read.</summary>
    public Dictionary<string, Stream> InputStreams { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the paths opened as inputs, in order, found or not.</summary>
    public List<string> OpenedInputs { get; } = [];

    /// <summary>Gets the folders made, in order.</summary>
    public List<string> Directories { get; } = [];

    public Dictionary<string, IReadOnlyList<string>> Programs { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the originals of the replacements that are neither moved nor deleted, in order.</summary>
    public List<string> OpenReplacements { get; } = [];

    /// <summary>Gets or sets what the content of a replacement is written to.</summary>
    public Func<MemoryStream> MakeReplacementContent { get; set; } = () => new MemoryStream();

    /// <summary>Gets or sets why no replacement can be moved over its original.</summary>
    public string? MoveFailure { get; set; }

    /// <summary>Gets the names in each folder that can be listed, by the folder's path as it is asked for.</summary>
    public Dictionary<string, IReadOnlyList<string>> Folders { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the folders asked for, in order, found or not.</summary>
    public List<string> ListedFolders { get; } = [];

    public IReadOnlyList<string>? NamesInFolder(string path)
    {
        this.ListedFolders.Add(path);
        return this.Folders.GetValueOrDefault(path);
    }

    public MillerFileRead ReadText(string path) =>
        this.Files.TryGetValue(path, out string? text) ? MillerFileRead.Success(text) : MillerFileRead.Failure($"open {path}: The system cannot find the file specified.");

    public Stream OpenInput(string path)
    {
        this.OpenedInputs.Add(path);
        return this.InputStreams.GetValueOrDefault(path)
            ?? (this.Files.TryGetValue(path, out string? text) ? new MemoryStream(Encoding.UTF8.GetBytes(text)) : throw new IOException($"open {path}: The system cannot find the file specified."));
    }

    public Stream OpenVerbFile(string path) => this.OpenInput(path);

    public IReadOnlyList<string> ReadPrograms(string path) =>
        this.Programs.TryGetValue(path, out IReadOnlyList<string>? programs)
            ? programs
            : throw new IOException($"GetFileAttributesEx {path}: The system cannot find the file specified.");

    public TextWriter Open(string path, bool append)
    {
        if (path.StartsWith("nodir/", StringComparison.Ordinal))
        {
            throw new IOException($"open {path}: The system cannot find the path specified.");
        }

        return new FileWriter(this, path, append ? this.Files.GetValueOrDefault(path, string.Empty) : string.Empty);
    }

    public void CreateDirectory(string path)
    {
        if (this.Files.ContainsKey(path))
        {
            throw new IOException($"mkdir {path}: The system cannot find the path specified.");
        }

        this.Directories.Add(path);
    }

    public void ThrowIfNotFound(string path)
    {
        if (!this.Files.ContainsKey(path))
        {
            throw new IOException($"GetFileAttributesEx {path}: The system cannot find the file specified.");
        }
    }

    public IMillerReplacementFile CreateReplacement(string path)
    {
        this.OpenReplacements.Add(path);
        return new Replacement(this, path);
    }

    public MillerFileStatus? ReadStatus(string path) =>
        this.Files.TryGetValue(path, out string? text) ? new MillerFileStatus(path, text.Length, 420, 0, false) : null;

    private sealed class Replacement(FakeMillerFiles files, string path) : IMillerReplacementFile
    {
        private readonly MemoryStream content = files.MakeReplacementContent();

        public Stream Content => this.content;

        public void ReplaceOriginal() =>
            files.Files[path] = files.MoveFailure is null ? Encoding.UTF8.GetString(this.content.ToArray()) : throw new IOException(files.MoveFailure);

        public void Dispose() => files.OpenReplacements.Remove(path);
    }

    private sealed class FileWriter(FakeMillerFiles files, string path, string existing) : StringWriter
    {
        protected override void Dispose(bool disposing)
        {
            files.Files[path] = existing + this.ToString();
            base.Dispose(disposing);
        }
    }
}
