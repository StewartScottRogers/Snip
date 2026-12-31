namespace Snip.Diff;

/// <summary><see cref="IDiffFileSystem"/> on the real disk. A pipe is opened too, as a shell's <c>&lt;(command)</c> gives one.</summary>
internal sealed class DiskDiffFileSystem : IDiffFileSystem
{
    /// <inheritdoc/>
    public bool IsDirectory(string path) => Directory.Exists(path);

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public (Stream Content, DateTime ModifiedUtc) Open(string path)
    {
        FileStream content = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return (content, File.GetLastWriteTimeUtc(content.SafeFileHandle));
    }
}
