using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>A path as fd shows it wherever it does not write the path's bytes: at a terminal, in colour, with another path separator and in errors.</summary>
internal static class FdShownPath
{
    /// <summary>Gives a path with U+FFFD for each character cut short, as Rust's <c>to_string_lossy</c> does.</summary>
    /// <param name="path">The path, as <see cref="PathBytes"/> reads it off Windows.</param>
    /// <param name="isWindows">Whether it is a Windows path, which holds no bytes.</param>
    /// <returns>The text.</returns>
    public static string Of(string path, bool isWindows) => isWindows ? path : PathBytes.ReplacementTextOf(path);
}
