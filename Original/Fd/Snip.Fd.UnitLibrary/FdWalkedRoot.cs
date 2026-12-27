namespace Snip.Fd;

/// <summary>
/// A search root as fd shows it and as the walk opens it. They differ off Windows for a root with <c>..</c> in it: the system takes
/// <c>..</c> from where a link before it leads, but .NET drops it from the text before it opens the path (ADR-0489).
/// </summary>
/// <param name="Shown">The root as results and errors show it.</param>
/// <param name="Walked">The root the walk is given.</param>
internal readonly record struct FdWalkedRoot(string Shown, string Walked)
{
    private const char UnixSeparator = '/';

    private const string ParentDirectory = "..";

    /// <summary>Picks what to walk for a root: off Windows the real path of one with a <c>..</c> in it, otherwise the root itself.</summary>
    /// <param name="root">The root as it is shown.</param>
    /// <param name="workingDirectory">The full path a relative root starts from.</param>
    /// <param name="isWindows">Whether the paths are those of Windows, which drops <c>..</c> from the text itself.</param>
    /// <param name="findRealPath">Gives the path without links that a path leads to, or <see langword="null"/> when there is none.</param>
    /// <returns>The root both ways.</returns>
    public static FdWalkedRoot Of(string root, string workingDirectory, bool isWindows, Func<string, string?> findRealPath)
    {
        bool hasParent = !isWindows && root.Split(UnixSeparator).Contains(ParentDirectory);
        return new(root, (hasParent ? findRealPath(Path.Combine(workingDirectory, root)) : null) ?? root);
    }

    /// <summary>Writes a path the walk produced below <see cref="Walked"/> as it lies below <see cref="Shown"/>.</summary>
    /// <param name="path">The walked root, or a path below it.</param>
    /// <returns>The path to show.</returns>
    public string Show(string path) => Shown == Walked ? path : Path.Join(Shown, path[Walked.Length..].TrimStart(UnixSeparator, Path.DirectorySeparatorChar));
}
