using Snip.UnixPaths;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// fd's <c>-C</c>/<c>--base-directory</c>. fd makes it the process's working directory; Snip must not, for the process may be a
/// program's that used the .NET API, so it gives the folder's full path to whatever reads a relative path or starts a command.
/// </summary>
internal static class FdBaseDirectory
{
    /// <summary>Gives where a path the user gave is found on disk.</summary>
    /// <param name="path">The path as given.</param>
    /// <param name="workingDirectory">The full path a relative path starts from.</param>
    /// <returns>
    /// <paramref name="path"/> joined to the working directory. A path below a drive's current folder, <c>Z:sub</c>, starts from the
    /// working directory when that is on the drive, and from the drive's current folder otherwise.
    /// </returns>
    public static string OnDisk(string path, string workingDirectory) => Path.GetPathRoot(path) is [_, ':']
        ? ListedPath.FromWorkingDirectory(path, workingDirectory)
        : Path.Combine(workingDirectory, path);

    /// <summary>Gives the working directory a search with a base directory has: fd's working directory after it went there.</summary>
    /// <param name="given">The base directory as given.</param>
    /// <param name="workingDirectory">The full path a relative base directory starts from.</param>
    /// <param name="runsCommands">Whether <c>-x</c> or <c>-X</c> is given, whose commands must start there.</param>
    /// <param name="isWindows">Whether the paths are those of Windows.</param>
    /// <param name="maySearch">Whether the user may go into a directory.</param>
    /// <param name="refusal">The line for standard error, or <see langword="null"/>.</param>
    /// <returns>
    /// The full path, on Linux and macOS without links, or <see langword="null"/> when there is no directory to go into, or when a
    /// command would have to start in one whose path is not UTF-8, which .NET cannot do.
    /// </returns>
    public static string? Enter(
        string given, string workingDirectory, bool runsCommands, bool isWindows, Func<string, bool> maySearch, out string? refusal)
    {
        refusal = DescribeRefusal(given, OnDisk(given, workingDirectory), isWindows, maySearch);
        if (refusal is not null)
        {
            return null;
        }

        string directory = Path.TrimEndingDirectorySeparator(FdPathFiles.AbsoluteSearchRoot(workingDirectory, given));
        refusal = runsCommands && !isWindows && PathBytes.HasByteOutsideUtf8(directory)
            ? "snip find: -x and -X cannot start a command in a --base-directory whose path is not UTF-8; nothing was done.\n"
            : null;
        return refusal is null ? directory : null;
    }

    private static string? DescribeRefusal(string given, string onDisk, bool isWindows, Func<string, bool> maySearch)
    {
        string quoted = FdSearchRoots.RustDebugQuoted(FdShownPath.Of(given, isWindows));
        if (!FdPathFiles.IsSearchDirectory(onDisk))
        {
            return $"[fd error]: The '--base-directory' path {quoted} is not a directory.\n";
        }

        return maySearch(onDisk)
            ? null
            : $"[fd error]: Could not set {quoted} as the current working directory: Permission denied (os error 13)\n";
    }
}
