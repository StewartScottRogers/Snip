namespace Snip.Ignore;

/// <summary>Which ignore files apply, and whether hidden entries are kept. The defaults are ripgrep's.</summary>
public sealed record IgnoreOptions
{
    /// <summary>
    /// The names of the upstream's own ignore files, such as <c>.fdignore</c> or <c>.rgignore</c>, highest precedence
    /// first. They override every other ignore file.
    /// </summary>
    public IReadOnlyList<string> CustomFileNames { get; init; } = [];

    /// <summary>Whether <c>.ignore</c> files apply.</summary>
    public bool UseDotIgnore { get; init; } = true;

    /// <summary>Whether <c>.gitignore</c> files apply.</summary>
    public bool UseGitIgnore { get; init; } = true;

    /// <summary>Whether a repository's <c>info/exclude</c> file applies.</summary>
    public bool UseGitExclude { get; init; } = true;

    /// <summary>
    /// Git's global excludes file, already located by the caller, or null for none. Its anchored patterns are relative
    /// to the working directory. A relative path is too.
    /// </summary>
    public string? GlobalGitIgnoreFile { get; init; }

    /// <summary>
    /// Ignore files named on the command line, with the lowest precedence of all; a later one overrides an earlier one.
    /// Their paths and their anchored patterns are relative to the working directory.
    /// </summary>
    public IReadOnlyList<string> ExplicitIgnoreFiles { get; init; } = [];

    /// <summary>Whether ignore files in the directories above the search root apply.</summary>
    public bool UseParentDirectories { get; init; } = true;

    /// <summary>
    /// Whether git's ignore files, the global one included, apply only inside a repository. When they do, those above a
    /// repository do not reach into it; when this is off, they do.
    /// </summary>
    public bool RequireGitRepository { get; init; } = true;

    /// <summary>
    /// Whether ASCII letters match in either case. It does not reach <see cref="ExplicitIgnoreFiles"/>, as in ripgrep.
    /// </summary>
    public bool CaseInsensitive { get; init; }

    /// <summary>Whether hidden entries are kept.</summary>
    public bool IncludeHidden { get; init; }
}
