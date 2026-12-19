namespace Snip.Bat.Syntax.Selection.Mapping;

/// <summary>The file name suffixes bat strips before it looks a syntax up again (bat's IgnoredSuffixes): backup and
/// template suffixes such as <c>~</c>, <c>.bak</c> and <c>.in</c>, then each <c>--ignored-suffix</c> in the order given.</summary>
public sealed class IgnoredSuffixes
{
    private static readonly string[] BatDefaults =
    [
        "~", ".bak", ".old", ".orig",
        ".dpkg-dist", ".dpkg-new", ".dpkg-old", ".dpkg-tmp", ".ucf-dist", ".ucf-new", ".ucf-old",
        ".rpmnew", ".rpmorig", ".rpmsave",
        ".in",
    ];

    private readonly List<string> suffixes = [.. BatDefaults];

    /// <summary>The suffixes, bat's own first, in the order they are tried.</summary>
    public IReadOnlyList<string> Suffixes => suffixes;

    /// <summary>Adds an <c>--ignored-suffix</c>; an empty one is left out, as bat leaves it out.</summary>
    /// <param name="suffix">The suffix, such as <c>.dev</c>.</param>
    public void Add(string suffix)
    {
        ArgumentNullException.ThrowIfNull(suffix);
        if (suffix.Length > 0)
        {
            suffixes.Add(suffix);
        }
    }

    /// <summary>Strips the first suffix, in order, that ends the file name.</summary>
    /// <param name="fileName">The file name.</param>
    /// <param name="stripped">The file name without the suffix, or empty when none ends it.</param>
    /// <returns><see langword="true"/> when a suffix was stripped.</returns>
    public bool TryStrip(string fileName, out string stripped)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        string? suffix = suffixes.FirstOrDefault(candidate => fileName.EndsWith(candidate, StringComparison.Ordinal));
        stripped = suffix is null ? "" : fileName[..^suffix.Length];
        return suffix is not null;
    }
}
