namespace Snip.Ignore;

/// <summary>Answers <see cref="IIgnoreFileSystem"/> from the real disk.</summary>
public sealed class DiskIgnoreFileSystem : IIgnoreFileSystem
{
    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
}
