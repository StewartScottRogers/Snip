namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// Reads a Git repository from the real file system.
/// </summary>
public sealed class DiskGitRepositoryFiles : IGitRepositoryFiles
{
    /// <inheritdoc/>
    public bool FileExists(string path) => File.Exists(path);

    /// <inheritdoc/>
    public bool DirectoryExists(string path) => Directory.Exists(path);

    /// <inheritdoc/>
    public byte[] ReadAllBytes(string path) => File.ReadAllBytes(path);

    /// <inheritdoc/>
    public IReadOnlyList<string> FilesWithExtension(string directory, string extension) =>
        Directory.Exists(directory) ? Directory.GetFiles(directory, "*" + extension) : [];
}
