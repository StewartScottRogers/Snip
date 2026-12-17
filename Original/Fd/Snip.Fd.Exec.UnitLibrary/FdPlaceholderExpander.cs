namespace Snip.Fd.Exec;

/// <summary>
/// Replaces a placeholder with its part of a path, writing every separator in that part as
/// <c>--path-separator</c> gives when it is set.
/// </summary>
public sealed class FdPlaceholderExpander
{
    private readonly FdPathSyntax syntax;
    private readonly FdPathParts parts;
    private readonly string? pathSeparator;

    /// <summary>Creates an expander for paths written in <paramref name="syntax"/>.</summary>
    /// <param name="syntax">How paths are written on the platform.</param>
    /// <param name="pathSeparator">fd's <c>--path-separator</c>, or <see langword="null"/> to keep separators as written.</param>
    public FdPlaceholderExpander(FdPathSyntax syntax, string? pathSeparator)
    {
        ArgumentNullException.ThrowIfNull(syntax);
        this.syntax = syntax;
        parts = new FdPathParts(syntax);
        this.pathSeparator = pathSeparator;
    }

    /// <summary>The text <paramref name="placeholder"/> stands for in <paramref name="path"/>.</summary>
    /// <param name="placeholder">The placeholder to expand.</param>
    /// <param name="path">A result's path as fd found it.</param>
    /// <returns>The placeholder's part of the path.</returns>
    public string Expand(FdPlaceholder placeholder, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        string part = placeholder switch
        {
            FdPlaceholder.Basename => parts.Basename(path),
            FdPlaceholder.Parent => parts.Parent(path),
            FdPlaceholder.PathWithoutExtension => parts.WithoutExtension(path),
            FdPlaceholder.BasenameWithoutExtension => FdPathParts.Stem(parts.Basename(path)),
            _ => path,
        };
        return pathSeparator is null ? part : ReplaceSeparators(part, pathSeparator);
    }

    private string ReplaceSeparators(string part, string separator)
    {
        System.Text.StringBuilder replaced = new(part.Length);
        foreach (char character in part)
        {
            _ = syntax.IsSeparator(character) ? replaced.Append(separator) : replaced.Append(character);
        }

        return replaced.ToString();
    }
}
