namespace Snip.Fzf.Source.Walking;

/// <summary>How fzf's walker writes paths.</summary>
/// <param name="onWindows">Whether fzf runs on Windows.</param>
/// <param name="usesForwardSlashes">Whether it writes forward slashes there.</param>
internal sealed class FzfWalkerPaths(bool onWindows, bool usesForwardSlashes)
{
    /// <summary>Gets the separator that ends a listed directory.</summary>
    public char Separator { get; } = onWindows && !usesForwardSlashes ? '\\' : '/';

    /// <summary>The last name of a path, as Go's <c>filepath.Base</c>: the separator for a path of nothing else.</summary>
    public string LastName(string path)
    {
        string name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        return name.Length == 0 ? Separator.ToString() : name;
    }

    /// <summary>The root as the walk starts from it: its trailing slashes go, except on Windows (fastwalk's <c>cleanRootPath</c>).</summary>
    public string CleanRoot(string root) => onWindows || root.Length == 0 ? root : root[0] + root[1..].TrimEnd('/');

    /// <summary>The path without the <c>./</c> it starts with (fzf's <c>trimPath</c>), which leaves <c>.</c> of <c>./</c>.</summary>
    public string Shown(string path)
    {
        string shown = usesForwardSlashes ? path.Replace('\\', '/') : path;
        while (shown.StartsWith("./", StringComparison.Ordinal) || shown.StartsWith(".\\", StringComparison.Ordinal))
        {
            shown = shown[2..];
        }

        return shown.Length == 0 ? "." : shown;
    }
}
