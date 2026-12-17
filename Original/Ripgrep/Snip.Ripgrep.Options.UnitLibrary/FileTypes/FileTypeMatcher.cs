using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>
/// Applies rg's <c>-t</c> and <c>-T</c> selections to paths: the selection whose type has a glob matching the
/// file name and that was given last decides, as the ignore crate's <c>Types::matched</c> does.
/// </summary>
public sealed class FileTypeMatcher
{
    private readonly IReadOnlyList<(bool IsSelect, GlobSet Globs)> _selections;
    private readonly bool _hasSelect;

    internal FileTypeMatcher(IReadOnlyList<(bool IsSelect, GlobSet Globs)> selections)
    {
        _selections = selections;
        _hasSelect = selections.Any(selection => selection.IsSelect);
    }

    /// <summary>Gives the selections' verdict on one path; only its file name is matched.</summary>
    /// <param name="path">The path, as the walk gives it.</param>
    /// <param name="isDirectory">Whether the path is a directory; the selections never judge a directory.</param>
    /// <returns>The verdict.</returns>
    public FileTypeVerdict Judge(string path, bool isDirectory)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (isDirectory || _selections.Count == 0)
        {
            return FileTypeVerdict.NoOpinion;
        }

        string? name = FileName(path);
        FileTypeVerdict? verdict = name is null ? null : LastMatchingSelection(name);
        return verdict ?? (_hasSelect ? FileTypeVerdict.Rejected : FileTypeVerdict.NoOpinion);
    }

    private FileTypeVerdict? LastMatchingSelection(string name)
    {
        for (int index = _selections.Count - 1; index >= 0; index--)
        {
            if (_selections[index].Globs.IsMatch(name))
            {
                return _selections[index].IsSelect ? FileTypeVerdict.Selected : FileTypeVerdict.Rejected;
            }
        }

        return null;
    }

    /// <summary>The last component of a path, as Rust's <c>Path::file_name</c> gives it; null for an empty path or one ending in <c>.</c> or <c>..</c>.</summary>
    private static string? FileName(string path)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name is "" or "." or ".." ? null : name;
    }
}
