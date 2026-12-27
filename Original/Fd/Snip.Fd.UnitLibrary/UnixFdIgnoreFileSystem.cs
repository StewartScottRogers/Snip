using System.Diagnostics.CodeAnalysis;
using Snip.Fd.Output;
using Snip.Ignore;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>
/// The disk ignore files are read from on Linux and macOS. A path that is not UTF-8 is read by its bytes, so the rules of the folder
/// named with U+FFFD beside it never count (ADR-0454).
/// </summary>
/// <param name="disk">Answers for every path in UTF-8.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. FdNameBytesTests run it elsewhere.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixFdIgnoreFileSystem(IIgnoreFileSystem disk) : IIgnoreFileSystem
{
    /// <inheritdoc/>
    public bool Exists(string path) => PathBytes.HasByteOutsideUtf8(path) ? UnixFdPathStatus.OfTarget(path) is not null : disk.Exists(path);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path) => PathBytes.HasByteOutsideUtf8(path) ? ReadByBytes(path) : disk.ReadFile(path);

    /// <inheritdoc/>
    public byte[]? ReadNamedFile(string path) => PathBytes.HasByteOutsideUtf8(path) ? ReadByBytes(path) : disk.ReadNamedFile(path);

    /// <inheritdoc/>
    public string? FindRealPath(string path) => FdPathFiles.RealUnixPath(path);

    // Only a regular file: a named pipe might never give an end.
    private static byte[]? ReadByBytes(string path) =>
        UnixFdPathStatus.OfTarget(path)?.Kind == FdFileKind.File ? PathFiles.ReadAllBytes(path) : null;
}
