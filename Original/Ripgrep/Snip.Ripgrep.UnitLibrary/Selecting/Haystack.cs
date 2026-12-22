namespace Snip.Ripgrep.Selecting;

/// <summary>One file to search, which ripgrep calls a haystack.</summary>
/// <param name="Path">The path as ripgrep prints it.</param>
/// <param name="FullPath">The full path; empty for standard input.</param>
/// <param name="IsExplicit">Whether the command line names it, rather than a walk having found it.</param>
internal sealed record Haystack(string Path, string FullPath, bool IsExplicit)
{
    /// <summary>Standard input.</summary>
    public static Haystack StandardInput { get; } = new("<stdin>", string.Empty, IsExplicit: true);

    /// <summary>Whether this is standard input.</summary>
    public bool IsStandardInput => ReferenceEquals(this, StandardInput);
}
