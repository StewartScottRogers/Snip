namespace Snip.Eza.Sorting;

/// <summary>Decides which entries of a directory eza 0.23.5 lists, from its filtering options.</summary>
/// <param name="options">The filtering options.</param>
/// <param name="windowsRules">True to hide entries by eza's Windows rule (see <see cref="HiddenEntryRule"/>).</param>
/// <param name="isGitIgnored">
/// Answers whether git ignores an entry of the directory being listed; asked only with <c>--git-ignore</c>. The
/// command answers it from the directory's ignore files.
/// </param>
public sealed class EzaEntryFilter(EzaFilterOptions options, bool windowsRules, Func<EzaEntry, bool> isGitIgnored)
{
    /// <summary>Gets a value indicating whether <c>.</c> and <c>..</c> are listed first in each directory (<c>-aa</c>).</summary>
    public bool ListsDotAndDotDot => options.DotFiles == DotFileVisibility.ShowWithDotAndDotDot;

    /// <summary>Returns whether eza lists the contents of a directory argument rather than the argument itself.</summary>
    /// <param name="argument">The argument's entry.</param>
    /// <returns>True when its contents are listed: a directory (or a link to one) without <c>-d</c>.</returns>
    public bool ListsContentsOf(EzaEntry argument) => argument.GroupsAsDirectory && !options.TreatDirectoriesAsFiles;

    /// <summary>Returns the entries eza lists, in the order given.</summary>
    /// <param name="entries">A directory's entries.</param>
    /// <returns>The entries kept.</returns>
    public IReadOnlyList<EzaEntry> Apply(IEnumerable<EzaEntry> entries) => [.. entries.Where(Keeps)];

    /// <summary>Returns whether eza lists one entry of a directory.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>True when it is listed.</returns>
    public bool Keeps(EzaEntry entry) =>
        KeepsHidden(entry)
        && KeepsKind(entry)
        && !options.IgnoreGlobs.Any(glob => glob.IsMatch(entry.Name))
        && !(options.GitIgnore && isGitIgnored(entry));

    private bool KeepsHidden(EzaEntry entry) =>
        options.DotFiles != DotFileVisibility.Hide || !HiddenEntryRule.IsHidden(entry, windowsRules);

    private bool KeepsKind(EzaEntry entry) =>
        options.OnlyDirectories == options.OnlyFiles ? KeepsWithoutKindFilter(entry) : KeepsWithKindFilter(entry);

    // Measured: -D with -f lists everything, --no-symlinks included.
    private bool KeepsWithoutKindFilter(EzaEntry entry) => options.OnlyDirectories || !(options.NoSymlinks && entry.IsSymlink);

    private bool KeepsWithKindFilter(EzaEntry entry) =>
        entry.IsSymlink ? KeepsSymlink(entry) : entry.IsDirectory == options.OnlyDirectories;

    private bool KeepsSymlink(EzaEntry entry) =>
        options.ShowSymlinks && !options.NoSymlinks && entry.LinksToDirectory == options.OnlyDirectories;
}
