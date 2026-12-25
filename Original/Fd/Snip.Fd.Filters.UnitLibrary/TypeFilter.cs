namespace Snip.Fd.Filters;

/// <summary>
/// fd's <c>-t</c> filter. The kinds named are alternatives; <c>x</c> and <c>e</c> instead narrow
/// them: <c>-t x</c> alone means executable files, <c>-t e</c> alone means empty files and
/// directories, and <c>-t e -t f</c> means empty files.
/// </summary>
public sealed class TypeFilter
{
    private static readonly Dictionary<string, EntryTypes> TypesByName = new(StringComparer.Ordinal)
    {
        ["f"] = EntryTypes.File,
        ["file"] = EntryTypes.File,
        ["d"] = EntryTypes.Directory,
        ["directory"] = EntryTypes.Directory,
        ["l"] = EntryTypes.Symlink,
        ["symlink"] = EntryTypes.Symlink,
        ["b"] = EntryTypes.BlockDevice,
        ["block-device"] = EntryTypes.BlockDevice,
        ["c"] = EntryTypes.CharDevice,
        ["char-device"] = EntryTypes.CharDevice,
        ["x"] = EntryTypes.Executable,
        ["executable"] = EntryTypes.Executable,
        ["e"] = EntryTypes.Empty,
        ["empty"] = EntryTypes.Empty,
        ["s"] = EntryTypes.Socket,
        ["socket"] = EntryTypes.Socket,
        ["p"] = EntryTypes.Pipe,
        ["pipe"] = EntryTypes.Pipe,
    };

    private const EntryTypes KindTypes = EntryTypes.File | EntryTypes.Directory | EntryTypes.Symlink
        | EntryTypes.BlockDevice | EntryTypes.CharDevice | EntryTypes.Socket | EntryTypes.Pipe;

    private readonly EntryTypes kinds;

    /// <summary>Creates the filter for the types named by every <c>-t</c> given.</summary>
    /// <param name="types">The union of the types named.</param>
    public TypeFilter(EntryTypes types)
    {
        ExecutablesOnly = types.HasFlag(EntryTypes.Executable);
        EmptyOnly = types.HasFlag(EntryTypes.Empty);
        kinds = types & KindTypes;
        if (ExecutablesOnly)
        {
            kinds |= EntryTypes.File;
        }

        if (EmptyOnly && (kinds & (EntryTypes.File | EntryTypes.Directory)) == EntryTypes.None)
        {
            kinds |= EntryTypes.File | EntryTypes.Directory;
        }
    }

    /// <summary>Whether only entries fd counts executable are kept (<c>-t x</c>).</summary>
    public bool ExecutablesOnly { get; }

    /// <summary>Whether only empty entries are kept (<c>-t e</c>).</summary>
    public bool EmptyOnly { get; }

    /// <summary>Whether a kind other than directories and links is kept, so that files must be told from pipes, sockets and devices.</summary>
    public bool NamesMoreThanDirectoriesAndLinks => (kinds & ~(EntryTypes.Directory | EntryTypes.Symlink)) != EntryTypes.None;

    /// <summary>Whether entries of a kind may be kept.</summary>
    /// <param name="kind">The kind.</param>
    public bool Names(EntryKind kind) => (kinds & KindOf(kind)) != EntryTypes.None;

    /// <summary>Reads one <c>-t</c> value: a type's full name or its one-letter form.</summary>
    /// <param name="name">The value as given.</param>
    /// <param name="type">The type it names, or <see cref="EntryTypes.None"/>.</param>
    /// <returns>Whether <paramref name="name"/> names a type.</returns>
    public static bool TryParseName(string name, out EntryTypes type) => TypesByName.TryGetValue(name, out type);

    /// <summary>Whether <paramref name="entry"/> is of one of the types the filter keeps.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsMatch(FilterEntry entry) =>
        Names(entry.Kind)
        && (!ExecutablesOnly || entry.IsExecutable)
        && (!EmptyOnly || entry.IsEmpty);

    private static EntryTypes KindOf(EntryKind kind) => kind switch
    {
        EntryKind.File => EntryTypes.File,
        EntryKind.Directory => EntryTypes.Directory,
        EntryKind.Symlink => EntryTypes.Symlink,
        EntryKind.BlockDevice => EntryTypes.BlockDevice,
        EntryKind.CharDevice => EntryTypes.CharDevice,
        EntryKind.Socket => EntryTypes.Socket,
        EntryKind.Pipe => EntryTypes.Pipe,
        _ => EntryTypes.None,
    };
}
