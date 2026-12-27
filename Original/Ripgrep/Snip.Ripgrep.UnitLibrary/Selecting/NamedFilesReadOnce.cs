using System.Collections.Concurrent;
using Snip.Ignore;

namespace Snip.Ripgrep.Selecting;

/// <summary>
/// Reads each file that the caller named once, and gives every later reading the same bytes or the same failure. rg reads an
/// <c>--ignore-file</c> once; here its rules are asked for by itself and again for every search root, and a pipe gives its
/// content only once. A second opening of a named pipe whose writer has gone would wait for ever.
/// </summary>
/// <param name="files">Where they are read.</param>
internal sealed class NamedFilesReadOnce(IIgnoreFileSystem files) : IIgnoreFileSystem
{
    // A Lazy keeps what it threw too, so a device without an end is not read up to the limit again.
    private readonly ConcurrentDictionary<string, Lazy<byte[]?>> named = new(StringComparer.Ordinal);

    /// <inheritdoc/>
    public bool Exists(string path) => files.Exists(path);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path) => files.ReadFile(path);

    /// <inheritdoc/>
    public byte[]? ReadNamedFile(string path) =>
        named.GetOrAdd(path, key => new Lazy<byte[]?>(() => files.ReadNamedFile(key))).Value;

    /// <inheritdoc/>
    public string? FindRealPath(string path) => files.FindRealPath(path);
}
