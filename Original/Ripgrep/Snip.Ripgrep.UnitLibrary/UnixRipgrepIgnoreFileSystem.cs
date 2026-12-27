using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Snip.Ignore;
using Snip.UnixPaths;

namespace Snip.Ripgrep;

/// <summary>
/// The disk ignore files are read from on Linux and macOS. A path that is not UTF-8 is read by its bytes, so the rules of the folder
/// or file named with U+FFFD beside it never count (ADR-0473).
/// </summary>
/// <param name="disk">Answers for every path in UTF-8.</param>
// Not measured: coverage is measured on Windows only, where this cannot run. The differential tests on Linux run it.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixRipgrepIgnoreFileSystem(IIgnoreFileSystem disk) : IIgnoreFileSystem
{
    // The longest path the system resolves; realpath writes no more.
    private const int LongestPath = 4096;

    /// <inheritdoc/>
    public bool Exists(string path) =>
        RipgrepPathFiles.Reached(path) is string reached
        && (PathBytes.HasByteOutsideUtf8(reached) ? UnixRipgrepPathStatus.OfTarget(reached) is not null : disk.Exists(reached));

    /// <inheritdoc/>
    public byte[]? ReadFile(string path)
    {
        if (RipgrepPathFiles.Reached(path) is not string reached)
        {
            return null;
        }

        return PathBytes.HasByteOutsideUtf8(reached) ? ReadByBytes(reached) : disk.ReadFile(reached);
    }

    /// <inheritdoc/>
    public byte[]? ReadNamedFile(string path)
    {
        string reached = RipgrepPathFiles.ReachedOrThrow(path);
        return PathBytes.HasByteOutsideUtf8(reached) ? ReadByBytes(reached) : disk.ReadNamedFile(reached);
    }

    /// <inheritdoc/>
    public string? FindRealPath(string path) => RealPathOf(path);

    /// <summary>Gives the one path without links that a path leads to, as <c>realpath</c> does, when <c>stat</c> reaches something by it.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it.</param>
    /// <returns>The real path, or <see langword="null"/> when the system reaches nothing by it or gives none.</returns>
    public static string? RealPathOf(string path)
    {
        // macOS's realpath takes ".." after a file as the folder that holds it, where stat refuses it as opening it would (ADR-0494).
        if (UnixRipgrepPathStatus.OfTarget(path) is null)
        {
            return null;
        }

        byte[] real = new byte[LongestPath];
        return ResolvePath(PathBytes.NullTerminated(path), real) == 0 ? null : PathBytes.TextOf(real.AsSpan(0, Array.IndexOf(real, (byte)0)));
    }

    // Only a regular file: a named pipe might never give an end.
    private static byte[]? ReadByBytes(string path) =>
        UnixRipgrepPathStatus.OfTarget(path) is { IsRegularFile: true } ? PathFiles.ReadAllBytes(path) : null;

    [DllImport("libc", EntryPoint = "realpath")]
    private static extern nint ResolvePath(byte[] path, [Out] byte[] resolved);
}
