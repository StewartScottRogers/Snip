namespace Snip.Eza.Git.Status;

/// <summary>An entry's --git status as eza shows it: the staged column (HEAD against the index), then the unstaged one (the index against the working tree).</summary>
/// <param name="Staged">What changed between HEAD's tree and the index.</param>
/// <param name="Unstaged">What changed between the index and the working tree.</param>
public readonly record struct GitStatus(GitStatusCode Staged, GitStatusCode Unstaged)
{
    // Indexed by GitStatusCode's value.
    private const string Letters = "-UTDMNI";

    /// <summary>Gets the status of an entry with no change in either column, "--".</summary>
    public static GitStatus Unmodified => default;

    /// <summary>Gets the two characters eza prints, such as "-M" or "N-".</summary>
    public string Text => string.Concat(Letter(Staged), Letter(Unstaged));

    /// <summary>Returns the character eza prints for one column.</summary>
    /// <param name="code">The column's status.</param>
    /// <returns>"-", "U", "T", "D", "M", "N" or "I".</returns>
    public static char Letter(GitStatusCode code) => Letters[(int)code];

    /// <summary>Combines two statuses the way eza aggregates a directory: per column, the higher rank wins, and Ignored counts as Unmodified.</summary>
    /// <param name="other">The status to combine with this one.</param>
    /// <returns>The combined status.</returns>
    public GitStatus Combine(GitStatus other) =>
        new(Outranking(Staged, other.Staged), Outranking(Unstaged, other.Unstaged));

    private static GitStatusCode Outranking(GitStatusCode first, GitStatusCode second)
    {
        GitStatusCode left = Aggregated(first);
        GitStatusCode right = Aggregated(second);
        return left >= right ? left : right;
    }

    private static GitStatusCode Aggregated(GitStatusCode code) => code == GitStatusCode.Ignored ? GitStatusCode.Unmodified : code;
}
