using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// What the tree and recursive walks share: reading one directory's listed entries in order, and deciding which
/// entries are walked into. A symbolic link is walked into only with <c>--follow-symlinks</c>; eza 0.23.5 then
/// follows link loops until <c>-L</c> stops it, and without <c>-L</c> never stops (ADR-0074), so without a level
/// the walk does not enter a link whose directory is already being walked.
/// </summary>
/// <param name="source">Reads the directories.</param>
/// <param name="options">The walk's options.</param>
internal sealed class DirectoryWalk(IEzaDirectorySource source, EzaWalkOptions options)
{
    /// <summary>Reads the entries eza lists in a directory, filtered and sorted.</summary>
    /// <param name="directoryPath">The directory.</param>
    /// <returns>The listed entries, in order, or why the directory could not be read.</returns>
    public DirectoryListing List(string directoryPath)
    {
        try
        {
            return new DirectoryListing(EzaEntrySorter.Sort(options.Filter.Apply(source.ReadEntries(directoryPath)), options.Sort), null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new DirectoryListing([], exception);
        }
    }

    /// <summary>Returns a directory's listed entries in the order a tree draws them and a recursion walks into them.</summary>
    /// <param name="listed">The entries, in the order <see cref="List"/> gives them.</param>
    /// <returns>The entries: those that sort alike reversed when <c>-r</c> reverses them (<see cref="EzaWalkOptions.ReversesTies"/>).</returns>
    public IReadOnlyList<EzaEntry> InWalkOrder(IReadOnlyList<EzaEntry> listed) =>
        options.ReversesTies && options.Sort.Reverse ? EzaEntrySorter.Sort(listed.Reverse(), options.Sort) : listed;

    /// <summary>Returns whether the walk lists the contents of an entry that is a directory or a link to one.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>True for a directory, or a link to one with <c>--follow-symlinks</c>.</returns>
    public bool IsWalkable(EzaEntry entry) => entry.IsDirectory || (options.FollowSymlinks && entry.LinksToDirectory);

    /// <summary>Returns whether <paramref name="depth"/> is within <c>-L</c>.</summary>
    /// <param name="depth">The depth, the argument's entries being depth 1.</param>
    /// <returns>True when there is no limit or the depth is at most the limit.</returns>
    public bool WithinLevel(int depth) => options.Level is not int level || depth <= level;

    /// <summary>Returns the identities of the directories being walked, for a walk that starts at a directory.</summary>
    /// <param name="directoryPath">The directory the walk starts at.</param>
    /// <returns>Its identity alone, or no identities when <c>-L</c> bounds the walk.</returns>
    public IReadOnlyList<string> StartChain(string directoryPath) => GuardsLoops ? [source.IdentityOf(directoryPath)] : [];

    /// <summary>
    /// Returns the chain of identities for walking into <paramref name="entry"/>, or null when the walk must not
    /// enter it because it is a link back to a directory already in <paramref name="chain"/>.
    /// </summary>
    /// <param name="entry">The entry to walk into.</param>
    /// <param name="entryPath">The entry's path.</param>
    /// <param name="chain">The identities of the directories being walked.</param>
    /// <returns>The chain for the entry's contents, or null to stop.</returns>
    public IReadOnlyList<string>? Enter(EzaEntry entry, string entryPath, IReadOnlyList<string> chain)
    {
        if (!GuardsLoops)
        {
            return chain;
        }

        string identity = source.IdentityOf(entryPath);
        return chain.Contains(identity) ? null : [.. chain, identity];
    }

    private bool GuardsLoops => options.FollowSymlinks && options.Level is null;
}
