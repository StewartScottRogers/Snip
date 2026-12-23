namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--type</c> (<c>-T</c>) and <c>--exclude-type</c> (<c>-E</c>): keeps or leaves out files by extension, case-insensitively; <c>--type</c> wins when both are given.</summary>
public sealed class FileTypeFilter : IScanFilter
{
    private readonly HashSet<string> _extensions;
    private readonly bool _including;

    /// <summary>Initializes a new instance of the <see cref="FileTypeFilter"/> class.</summary>
    /// <param name="includeTypes">The extensions to keep (<c>--type</c>), with or without a leading dot.</param>
    /// <param name="excludeTypes">The extensions to leave out (<c>--exclude-type</c>), used only when <paramref name="includeTypes"/> is empty.</param>
    public FileTypeFilter(IReadOnlyCollection<string> includeTypes, IReadOnlyCollection<string> excludeTypes)
    {
        ArgumentNullException.ThrowIfNull(includeTypes);
        ArgumentNullException.ThrowIfNull(excludeTypes);
        _including = includeTypes.Count > 0;
        _extensions = new HashSet<string>(
            (_including ? includeTypes : excludeTypes).Select(type => RemoveLeadingDot(type.ToLowerInvariant())),
            StringComparer.Ordinal);
    }

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory) => true;

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        string? extension = ExtensionOf(file.Name);
        if (extension is null)
        {
            return !_including;
        }

        return _extensions.Contains(extension) == _including;
    }

    /// <inheritdoc/>
    public bool MayIncludeByName(ScanEntry file) => IncludesFile(file);

    /// <inheritdoc/>
    public bool FiltersFiles => _extensions.Count > 0;

    /// <summary>Gives a name's extension as gdu compares it: Go's <c>filepath.Ext</c> without its dot, lower case.</summary>
    /// <param name="name">The file's name.</param>
    /// <returns>The extension (empty for a name ending in a dot), or <see langword="null"/> for a name without a dot.</returns>
    internal static string? ExtensionOf(string name)
    {
        int dot = name.LastIndexOf('.');
        return dot < 0 ? null : name[(dot + 1)..].ToLowerInvariant();
    }

    private static string RemoveLeadingDot(string type) => type.StartsWith('.') ? type[1..] : type;
}
