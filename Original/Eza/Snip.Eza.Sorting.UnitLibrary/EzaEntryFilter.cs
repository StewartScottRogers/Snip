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
    /// <summary>Gets a value indicating whether <c>.</c> and <c>..</c> are listed first in each directory (<c>-aa</c>), but for those <see cref="PrintsDotEntry"/> leaves out.</summary>
    public bool ListsDotAndDotDot => options.DotFiles == DotFileVisibility.ShowWithDotAndDotDot;

    /// <summary>Returns whether <c>-aa</c> prints <c>.</c> or <c>..</c>: the kind filters and <c>-I</c> can leave it out, but <c>--git-ignore</c> cannot.</summary>
    /// <param name="entry">The entry named <c>.</c> or <c>..</c>: a directory, or the link the directory was reached through.</param>
    /// <returns>True when it is printed.</returns>
    public bool PrintsDotEntry(EzaEntry entry) => KeepsKind(entry) && Prints(entry) && !IsIgnored(entry);

    /// <summary>Returns whether eza lists the contents of a directory argument rather than the argument itself.</summary>
    /// <param name="argument">The argument's entry.</param>
    /// <returns>True when its contents are listed: a directory (or a link to one) without <c>-d</c>.</returns>
    public bool ListsContentsOf(EzaEntry argument) => argument.GroupsAsDirectory && !options.TreatDirectoriesAsFiles;

    /// <summary>Returns the entries eza lists or walks into, in the order given.</summary>
    /// <param name="entries">A directory's entries.</param>
    /// <returns>The entries kept.</returns>
    public IReadOnlyList<EzaEntry> Apply(IEnumerable<EzaEntry> entries) => [.. entries.Where(Keeps)];

    /// <summary>Returns whether eza lists one entry of a directory, or walks into it.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>True when it is kept; <see cref="Prints"/> tells whether a recursion also prints its name.</returns>
    public bool Keeps(EzaEntry entry) =>
        KeepsHidden(entry)
        && KeepsKind(entry)
        && !IsIgnored(entry)
        && !(options.GitIgnore && isGitIgnored(entry));

    /// <summary>Returns whether a directory's listing prints an entry it keeps: <c>-R -f</c> walks into the directories without naming them.</summary>
    /// <param name="entry">An entry <see cref="Keeps"/> keeps.</param>
    /// <returns>True when its name is printed.</returns>
    public bool Prints(EzaEntry entry) => !(options.EntersDirectories && options.OnlyFiles && entry.IsDirectory);

    private bool IsIgnored(EzaEntry entry) => options.IgnoreGlobs.Any(glob => glob.IsMatch(entry.Name));

    private bool KeepsHidden(EzaEntry entry) =>
        options.DotFiles != DotFileVisibility.Hide || !HiddenEntryRule.IsHidden(entry, windowsRules);

    private bool KeepsKind(EzaEntry entry)
    {
        if (KeepsEveryKind())
        {
            return true;
        }

        if (entry.IsSymlink)
        {
            return KeepsSymlink(entry);
        }

        return options.OnlyDirectories == options.OnlyFiles || entry.IsDirectory == options.OnlyDirectories;
    }

    // Measured: these combinations cancel each other, and -f filters nothing where directories are entered (see Prints).
    private bool KeepsEveryKind() => options.OnlyFiles
        ? options.EntersDirectories || options.OnlyDirectories || options.NoSymlinks
        : options.ShowSymlinks && options.NoSymlinks;

    // Reached with at most one of -D and -f, and with --no-symlinks only without --show-symlinks and -f.
    private bool KeepsSymlink(EzaEntry entry) => options.OnlyDirectories || options.OnlyFiles
        ? options.ShowSymlinks && entry.LinksToDirectory == options.OnlyDirectories
        : !options.NoSymlinks;
}
