using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Names;

/// <summary>The kind indicator <c>-F</c>/<c>--classify</c> prints after a name.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Windows): a directory gets <c>/</c>, a symbolic link shown without its target (the grid) gets
/// <c>@</c>, a regular file nothing; Windows has no execute bit, so <c>run.exe</c> gets nothing. The marks for an executable
/// (<c>*</c>), a pipe (<c>|</c>) and a socket (<c>=</c>) follow eza's documented <c>ls -F</c> convention, since Windows cannot
/// make those entries to measure (ADR-0064). The mark is printed after the colour reset, uncoloured.
/// </remarks>
public static class ClassifyMark
{
    /// <summary>Returns the mark of an entry.</summary>
    /// <param name="kind">The entry's kind; for a symbolic link shown with its target, the target's kind.</param>
    /// <param name="isExecutable">Whether a regular file is executable.</param>
    /// <returns>The mark, or the empty string.</returns>
    public static string For(EntryKind kind, bool isExecutable) => kind switch
    {
        EntryKind.Directory => "/",
        EntryKind.Symlink => "@",
        EntryKind.Pipe => "|",
        EntryKind.Socket => "=",
        EntryKind.File when isExecutable => "*",
        _ => string.Empty,
    };
}
