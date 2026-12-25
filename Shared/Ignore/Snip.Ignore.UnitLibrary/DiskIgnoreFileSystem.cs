using Microsoft.Win32.SafeHandles;

namespace Snip.Ignore;

/// <summary>Answers <see cref="IIgnoreFileSystem"/> from the real disk.</summary>
public sealed class DiskIgnoreFileSystem : IIgnoreFileSystem
{
    /// <summary>The most bytes read of a named file that is not a regular one. A device such as <c>/dev/zero</c> has no end.</summary>
    internal const int StreamLimit = 64 << 20;

    /// <inheritdoc/>
    public bool Exists(string path) => Path.Exists(path);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path)
    {
        if (!File.Exists(path) || !OpenedFile.OpensWithoutWaiting(path))
        {
            return null;
        }

        // Asked again of the open file, because another may have taken the path since.
        using SafeFileHandle file = File.OpenHandle(path);
        return OpenedFile.IsRegular(file) ? OpenedFile.ReadToEnd(file, Array.MaxLength) : null;
    }

    /// <inheritdoc/>
    public byte[]? ReadNamedFile(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        using SafeFileHandle file = File.OpenHandle(path);
        return OpenedFile.ReadToEnd(file, OpenedFile.IsRegular(file) ? Array.MaxLength : StreamLimit);
    }

    /// <inheritdoc/>
    public string? FindRealPath(string path) => RealPath.Of(path);
}
