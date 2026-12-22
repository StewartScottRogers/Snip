using Snip.Fzf.Options.Typed.Walker;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// The directories fzf's walker neither lists nor enters: hidden ones without <c>--walker=hidden</c>, and those
/// <c>--walker-skip</c> names, by their name or, for a value that holds a separator, by the end of their path.
/// </summary>
internal sealed class FzfSkippedDirectories
{
    private readonly FzfWalkerPaths paths;
    private readonly bool listsHidden;
    private readonly HashSet<string> names;
    private readonly HashSet<string> wholePaths;
    private readonly string[] pathEnds;

    /// <summary>Reads the rules from the walker's settings.</summary>
    /// <param name="settings">The walker's settings.</param>
    /// <param name="paths">How the walker writes paths.</param>
    /// <param name="onWindows">Whether a value is a path when it holds a backslash rather than a slash.</param>
    public FzfSkippedDirectories(FzfWalkerSettings settings, FzfWalkerPaths paths, bool onWindows)
    {
        this.paths = paths;
        listsHidden = settings.Hidden;
        ILookup<bool, string> isPath = settings.Skip.ToLookup(value => value.Contains(onWindows ? '\\' : '/'));
        names = [.. isPath[false]];

        // 'foo/bar' skips 'foo/bar' and 'baz/foo/bar' but not 'bazfoo/bar'; '/bar' skips every 'bar' below a root.
        wholePaths = [.. isPath[true].Where(value => !value.StartsWith(paths.Separator))];
        pathEnds = [.. isPath[true].Select(value => value.StartsWith(paths.Separator) ? value : paths.Separator + value)];
    }

    /// <summary>Whether the directory is skipped.</summary>
    /// <param name="path">Its path as fzf shows it, before the separator that ends it.</param>
    public bool Contains(string path)
    {
        string name = paths.LastName(path);
        return IsHidden(name)
            || names.Contains(name)
            || wholePaths.Contains(path)
            || pathEnds.Any(end => path.EndsWith(end, StringComparison.Ordinal));
    }

    private bool IsHidden(string name) => !listsHidden && name.StartsWith('.') && name != "..";
}
