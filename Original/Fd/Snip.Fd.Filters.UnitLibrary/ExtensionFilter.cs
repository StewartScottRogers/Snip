namespace Snip.Fd.Filters;

/// <summary>
/// fd's <c>-e</c> filter: the name ends in a dot and one of the extensions, compared without case,
/// with at least one character before that dot. A leading dot on an extension is dropped, and an
/// extension may itself hold dots (<c>tar.gz</c>). Directories are matched like files.
/// </summary>
public sealed class ExtensionFilter
{
    private readonly string[] suffixes;

    /// <summary>Creates the filter for every <c>-e</c> given.</summary>
    /// <param name="extensions">The extensions as given.</param>
    public ExtensionFilter(IEnumerable<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        suffixes = [.. extensions.Select(extension => "." + extension.TrimStart('.'))];
    }

    /// <summary>Whether <paramref name="name"/> has one of the extensions.</summary>
    /// <param name="name">The entry's file name.</param>
    public bool IsMatch(string name) =>
        suffixes.Any(suffix => name.Length > suffix.Length && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
}
