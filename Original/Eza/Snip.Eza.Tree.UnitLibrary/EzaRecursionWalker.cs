namespace Snip.Eza.Tree;

/// <summary>
/// Walks one directory argument for eza 0.23.5's <c>--recurse</c> view: the argument's listing, then each listed
/// directory's, depth first in listing order. Measured: <c>-L N</c> lists a directory at depth d only when
/// d + 2 &lt;= N, so <c>-L1</c> and <c>-L2</c> both list the argument alone.
/// </summary>
public sealed class EzaRecursionWalker
{
    private readonly DirectoryWalk walk;

    /// <summary>Initializes a new instance of the <see cref="EzaRecursionWalker"/> class.</summary>
    /// <param name="source">Reads the directories.</param>
    /// <param name="options">The walk's options.</param>
    public EzaRecursionWalker(IEzaDirectorySource source, EzaWalkOptions options) => walk = new DirectoryWalk(source, options);

    /// <summary>Returns the sections for one directory argument, the argument's own first.</summary>
    /// <param name="argumentPath">The argument as given.</param>
    /// <returns>The sections in eza's order.</returns>
    public IReadOnlyList<RecursionSection> Walk(string argumentPath)
    {
        List<RecursionSection> sections = [];
        AddSection(sections, argumentPath, 0, walk.StartChain(argumentPath));
        return sections;
    }

    private void AddSection(List<RecursionSection> sections, string directoryPath, int depth, IReadOnlyList<string> chain)
    {
        RecursionSection section = new(directoryPath, depth, walk.ListedEntries(directoryPath));
        sections.Add(section);
        foreach (Sorting.EzaEntry entry in section.Entries)
        {
            string path = Path.Join(directoryPath, entry.Name);
            // The entry is a directory at depth + 1, listed only when (depth + 1) + 2 <= -L.
            if (walk.IsWalkable(entry) && walk.WithinLevel(depth + 3) && walk.Enter(entry, path, chain) is { } inner)
            {
                AddSection(sections, path, depth + 1, inner);
            }
        }
    }
}
