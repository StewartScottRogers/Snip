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
    private readonly bool executablesOnly;
    private readonly bool emptyOnly;

    /// <summary>Creates the filter for the types named by every <c>-t</c> given.</summary>
    /// <param name="types">The union of the types named.</param>
    public TypeFilter(EntryTypes types)
    {
        executablesOnly = types.HasFlag(EntryTypes.Executable);
        emptyOnly = types.HasFlag(EntryTypes.Empty);
        kinds = types & KindTypes;
        if (executablesOnly)
        {
            kinds |= EntryTypes.File;
        }

        if (emptyOnly && (kinds & (EntryTypes.File | EntryTypes.Directory)) == EntryTypes.None)
        {
            kinds |= EntryTypes.File | EntryTypes.Directory;
        }
    }

    /// <summary>Reads one <c>-t</c> value: a type's full name or its one-letter form.</summary>
    /// <param name="name">The value as given.</param>
    /// <param name="type">The type it names, or <see cref="EntryTypes.None"/>.</param>
    /// <returns>Whether <paramref name="name"/> names a type.</returns>
    public static bool TryParseName(string name, out EntryTypes type) => TypesByName.TryGetValue(name, out type);

    /// <summary>Whether <paramref name="entry"/> is of one of the types the filter keeps.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsMatch(FilterEntry entry) =>
        (kinds & KindOf(entry.Kind)) != EntryTypes.None
        && (!executablesOnly || entry.IsExecutable)
        && (!emptyOnly || entry.IsEmpty);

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
