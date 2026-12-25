using Snip.Eza.Sorting;
using Snip.Eza.Tree;

namespace Snip.Eza.Listing;

/// <summary>
/// Reads directories for the listings and answers <see cref="EzaEntryFilter"/>'s question, whether git ignores an entry,
/// for the directory read last: the filter is given each directory's entries as soon as they are read, and knows only their names.
/// </summary>
/// <param name="source">Reads the directories.</param>
/// <param name="repositories">The repositories read.</param>
internal sealed class EzaGitIgnoreSource(IEzaDirectorySource source, EzaGitRepositories repositories) : IEzaDirectorySource
{
    private string directoryReadLast = string.Empty;

    /// <inheritdoc/>
    public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath)
    {
        directoryReadLast = directoryPath;
        return source.ReadEntries(directoryPath);
    }

    /// <inheritdoc/>
    public string IdentityOf(string directoryPath) => source.IdentityOf(directoryPath);

    /// <summary>Returns whether git ignores an entry of the directory read last.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns><see langword="true"/> when <c>--git-ignore</c> leaves it out.</returns>
    public bool IsGitIgnored(EzaEntry entry) => repositories.IsIgnored(Path.Join(directoryReadLast, entry.NameInDirectory), entry.IsDirectory);
}
