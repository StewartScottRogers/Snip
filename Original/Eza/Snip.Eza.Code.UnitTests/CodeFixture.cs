using Snip.Eza.Metadata;
using Snip.Eza.Metadata.Reading;

namespace Snip.Eza.Code;

/// <summary>A temporary directory of files to count, and a metadata reader over it that can pretend.</summary>
internal sealed class CodeFixture : IEntryMetadataReader, IDisposable
{
    private readonly SystemEntryMetadataReader system = new();

    public CodeFixture() => Directory.CreateDirectory(Root);

    /// <summary>Gets the directory.</summary>
    public string Root { get; } = Path.Join(Path.GetTempPath(), "snip-eza-code-" + Guid.NewGuid().ToString("N"));

    /// <summary>Gets the paths whose metadata cannot be read, and why.</summary>
    public Dictionary<string, Exception> Unreadable { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the paths that read as another kind of entry.</summary>
    public Dictionary<string, EntryKind> Kinds { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets the environment variables.</summary>
    public Dictionary<string, string> Environment { get; } = new(StringComparer.Ordinal);

    /// <summary>Returns the full path of an entry named with <c>/</c>.</summary>
    /// <param name="path">The path below the root.</param>
    /// <returns>The full path.</returns>
    public string PathOf(string path) => Path.Join([Root, .. path.Split('/')]);

    /// <summary>Writes a file, making its directories.</summary>
    /// <param name="path">The path below the root, with <c>/</c>.</param>
    /// <param name="text">The text.</param>
    /// <returns>This fixture.</returns>
    public CodeFixture File(string path, string text = "x\n")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathOf(path))!);
        System.IO.File.WriteAllText(PathOf(path), text);
        return this;
    }

    /// <summary>Makes the root a git repository.</summary>
    /// <returns>This fixture.</returns>
    public CodeFixture Repository()
    {
        Directory.CreateDirectory(PathOf(".git/objects"));
        Directory.CreateDirectory(PathOf(".git/refs"));
        return File(".git/HEAD", "ref: refs/heads/main\n");
    }

    public string? ReadEnvironmentVariable(string name) => Environment.GetValueOrDefault(name);

    public EntryMetadata Read(string path)
    {
        if (Unreadable.TryGetValue(path, out Exception? exception))
        {
            throw exception;
        }

        EntryMetadata metadata = system.Read(path);
        return Kinds.TryGetValue(path, out EntryKind kind) ? metadata with { Kind = kind } : metadata;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
