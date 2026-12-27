using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// Walks one directory argument for eza 0.23.5's <c>--recurse</c> view: the argument's listing, then each kept
/// directory's, depth first in the order <see cref="DirectoryWalk.InWalkOrder"/> gives. With <c>-f</c> the directories are kept, but not named.
/// Measured: <c>-L N</c> lists a directory below the argument only when its path, as the heading writes it, has fewer than N components, so the
/// argument's own components use up levels: the first directories appear at <c>-L2</c> below <c>.</c>, at <c>-L3</c> below <c>src</c> and at
/// <c>-L4</c> below <c>src/lib</c>. A drive, a share and the root each count as one component and so does <c>..</c>; <c>.</c> counts as none.
/// </summary>
public sealed class EzaRecursionWalker
{
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    private readonly DirectoryWalk walk;
    private readonly EzaEntryFilter filter;

    /// <summary>Initializes a new instance of the <see cref="EzaRecursionWalker"/> class.</summary>
    /// <param name="source">Reads the directories.</param>
    /// <param name="options">The walk's options.</param>
    public EzaRecursionWalker(IEzaDirectorySource source, EzaWalkOptions options)
    {
        walk = new DirectoryWalk(source, options);
        filter = options.Filter;
    }

    /// <summary>Returns the sections for one directory argument, the argument's own first.</summary>
    /// <param name="argumentPath">The argument as given.</param>
    /// <returns>The sections in eza's order.</returns>
    public IReadOnlyList<RecursionSection> Walk(string argumentPath)
    {
        List<RecursionSection> sections = [];
        AddSection(sections, argumentPath, 0, ComponentCount(argumentPath), walk.StartChain(argumentPath));
        return sections;
    }

    /// <summary>Returns the section of one directory argument alone, as eza lists it without <c>--recurse</c>.</summary>
    /// <param name="argumentPath">The argument as given.</param>
    /// <returns>The argument's section.</returns>
    public RecursionSection ListArgument(string argumentPath) => Section(argumentPath, 0, walk.List(argumentPath));

    private RecursionSection Section(string directoryPath, int depth, DirectoryListing listing) =>
        new(directoryPath, depth, [.. listing.Entries.Where(filter.Prints)]) { ReadFailure = listing.ReadFailure };

    private void AddSection(List<RecursionSection> sections, string directoryPath, int depth, int components, IReadOnlyList<string> chain)
    {
        DirectoryListing listing = walk.List(directoryPath);
        sections.Add(Section(directoryPath, depth, listing));
        foreach (EzaEntry entry in walk.InWalkOrder(listing.Entries))
        {
            string path = EzaChildPath.Join(directoryPath, entry.NameInDirectory);
            // The entry's path has one component more than its directory's, and must have fewer than -L.
            if (walk.IsWalkable(entry) && walk.WithinLevel(components + 2) && walk.Enter(entry, path, chain) is { } inner)
            {
                AddSection(sections, path, depth + 1, components + 1, inner);
            }
        }
    }

    private static int ComponentCount(string path)
    {
        ReadOnlySpan<char> root = Path.GetPathRoot(path.AsSpan());
        return RootComponentCount(root.Length)
            + path[root.Length..].Split(Separators, StringSplitOptions.RemoveEmptyEntries).Count(component => component != ".");
    }

    // The root alone (/) or a drive alone (C:) is one component; a drive with its root (C:\) is two, and so is a share, which always has a root.
    private static int RootComponentCount(int rootLength) => rootLength switch
    {
        0 => 0,
        1 or 2 => 1,
        _ => 2,
    };
}
