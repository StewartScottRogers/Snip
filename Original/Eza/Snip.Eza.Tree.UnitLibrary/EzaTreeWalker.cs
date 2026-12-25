using Snip.Eza.Sorting;

namespace Snip.Eza.Tree;

/// <summary>
/// Walks one argument for eza 0.23.5's <c>--tree</c> view: the argument's own line, then every listed entry below
/// it, depth first, each directory's entries filtered and sorted. <c>-L N</c> shows entries down to depth N.
/// </summary>
public sealed class EzaTreeWalker
{
    /// <summary>Drawn before an entry that has more entries after it in its directory.</summary>
    public const string MiddleBranch = "├── ";

    /// <summary>Drawn before the last entry of its directory.</summary>
    public const string LastBranch = "└── ";

    /// <summary>Drawn below an entry that has more entries after it, beside its own entries.</summary>
    public const string ContinuingIndent = "│   ";

    /// <summary>Drawn below the last entry of its directory, beside its own entries.</summary>
    public const string EmptyIndent = "    ";

    private readonly DirectoryWalk walk;

    /// <summary>Initializes a new instance of the <see cref="EzaTreeWalker"/> class.</summary>
    /// <param name="source">Reads the directories.</param>
    /// <param name="options">The walk's options.</param>
    public EzaTreeWalker(IEzaDirectorySource source, EzaWalkOptions options) => walk = new DirectoryWalk(source, options);

    /// <summary>Returns the tree's lines for one argument.</summary>
    /// <param name="argumentPath">The argument as given.</param>
    /// <param name="argument">The argument's entry.</param>
    /// <returns>The root line, then the lines below it.</returns>
    public IReadOnlyList<TreeLine> Walk(string argumentPath, EzaEntry argument)
    {
        List<TreeLine> lines = [new TreeLine(argument, argumentPath, 0, string.Empty)];
        if (walk.IsWalkable(argument))
        {
            AddEntries(lines, argumentPath, 1, string.Empty, walk.StartChain(argumentPath));
        }

        return lines;
    }

    private void AddEntries(List<TreeLine> lines, string directoryPath, int depth, string indent, IReadOnlyList<string> chain)
    {
        if (!walk.WithinLevel(depth))
        {
            return;
        }

        DirectoryListing listing = walk.List(directoryPath);
        IReadOnlyList<EzaEntry> entries = walk.InWalkOrder(listing.Entries);
        // The line added last is the directory's own.
        lines[^1] = lines[^1] with { ReadFailure = listing.ReadFailure };
        for (int index = 0; index < entries.Count; index++)
        {
            bool last = index == entries.Count - 1;
            EzaEntry entry = entries[index];
            string path = System.IO.Path.Join(directoryPath, entry.NameInDirectory);
            lines.Add(new TreeLine(entry, path, depth, indent + (last ? LastBranch : MiddleBranch)));
            AddEntriesBelow(lines, entry, path, depth + 1, indent + (last ? EmptyIndent : ContinuingIndent), chain);
        }
    }

    private void AddEntriesBelow(List<TreeLine> lines, EzaEntry entry, string path, int depth, string indent, IReadOnlyList<string> chain)
    {
        if (walk.IsWalkable(entry) && walk.WithinLevel(depth) && walk.Enter(entry, path, chain) is { } inner)
        {
            AddEntries(lines, path, depth, indent, inner);
        }
    }
}
