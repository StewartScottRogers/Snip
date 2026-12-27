namespace Snip.Ripgrep.Selecting;

/// <summary>
/// A path of the command line as rg shows it and as the walk opens it. They differ off Windows for one with <c>..</c> in it
/// (<see cref="ParentResolvedPath"/>).
/// </summary>
/// <param name="Shown">The path as it was given.</param>
/// <param name="Walked">The path the walk is given; null when the system reaches nothing by <paramref name="Shown"/>.</param>
internal readonly record struct SearchRoot(string Shown, string? Walked)
{
    /// <summary>Whether the walk is given another path than the one shown.</summary>
    public bool IsRerouted => Walked != Shown;

    /// <summary>Picks what to walk for a path.</summary>
    /// <param name="path">The path as it was given.</param>
    /// <param name="workingDirectory">The full path a relative path starts from.</param>
    /// <param name="isWindows">Whether the paths are those of Windows.</param>
    /// <param name="findRealPath">Gives the path without links that a path leads to, or <see langword="null"/> when there is none.</param>
    public static SearchRoot Of(string path, string workingDirectory, bool isWindows, Func<string, string?> findRealPath)
    {
        string full = Path.Combine(workingDirectory, path);
        string? reached = ParentResolvedPath.Of(full, isWindows, findRealPath);
        return new SearchRoot(path, reached == full ? path : reached);
    }

    /// <summary>Writes a path the walk produced below <see cref="Walked"/> as it lies below <see cref="Shown"/>.</summary>
    /// <param name="path">The walked path, or a path below it.</param>
    public string Show(string path) => IsRerouted ? Path.Join(Shown, path[Walked!.Length..].TrimStart('/', Path.DirectorySeparatorChar)) : path;
}
