namespace Snip.Ripgrep.Options.FileTypes;

/// <summary>
/// Applies rg's <c>-t</c> and <c>-T</c> selections to paths: the selection whose type has a glob matching the
/// file name and that was given last decides, as the ignore crate's <c>Types::matched</c> does.
/// </summary>
public sealed class FileTypeMatcher
{
    private readonly List<FileTypeSelection> _selections;
    private readonly bool _hasSelect;

    internal FileTypeMatcher(List<FileTypeSelection> selections)
    {
        _selections = selections;
        _hasSelect = selections.Exists(selection => selection.IsSelect);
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

        FileTypeSelection? deciding = LastMatchingSelection(path);
        if (deciding is null)
        {
            return _hasSelect ? FileTypeVerdict.Rejected : FileTypeVerdict.NoOpinion;
        }

        return deciding.IsSelect ? FileTypeVerdict.Selected : FileTypeVerdict.Rejected;
    }

    /// <summary>The type whose glob decides about a path that is not a directory; null when none matches it.</summary>
    /// <param name="path">The path, as the walk gives it.</param>
    /// <returns>The type of the last selection that matches.</returns>
    public FileTypeDefinition? FindDecidingType(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return LastMatchingSelection(path)?.Type;
    }

    private FileTypeSelection? LastMatchingSelection(string path) =>
        FileName(path) is string name ? _selections.FindLast(selection => selection.Globs.IsMatch(name)) : null;

    /// <summary>The last component of a path, as Rust's <c>Path::file_name</c> gives it; null for an empty path or one ending in <c>.</c> or <c>..</c>.</summary>
    private static string? FileName(string path)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        return name is "" or "." or ".." ? null : name;
    }
}
