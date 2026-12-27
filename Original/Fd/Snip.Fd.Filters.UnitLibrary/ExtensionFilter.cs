using Snip.RustRegex;

namespace Snip.Fd.Filters;

/// <summary>
/// fd's <c>-e</c> filter: the name ends in a dot and one of the extensions, compared without case, as fd's regex crate does (<see cref="CaseFolding"/>),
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
        suffixes = [.. extensions.Select(extension => CaseFolding.Fold("." + extension.TrimStart('.')))];
    }

    /// <summary>Whether <paramref name="name"/> has one of the extensions.</summary>
    /// <param name="name">The entry's file name.</param>
    public bool IsMatch(string name)
    {
        // Folding changes no length, so one comparison of what is folded serves all extensions.
        string folded = CaseFolding.Fold(name);
        return suffixes.Any(suffix => folded.Length > suffix.Length && folded.EndsWith(suffix, StringComparison.Ordinal));
    }
}
