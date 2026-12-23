namespace Snip.Gdu.Scanner.Archives;

/// <summary>The type letters of tar entries that are read in a way of their own.</summary>
internal static class TarEntryType
{
    /// <summary>A regular file.</summary>
    public const char RegularFile = '0';

    /// <summary>A regular file in archives older than POSIX, or a directory when its path ends in <c>/</c>.</summary>
    public const char OldRegularFile = '\0';

    /// <summary>A hard link to an earlier entry.</summary>
    public const char HardLink = '1';

    /// <summary>A symbolic link.</summary>
    public const char SymbolicLink = '2';

    /// <summary>A directory.</summary>
    public const char Directory = '5';

    /// <summary>The last of the types that never have data, whatever their size field says (<see cref="HardLink"/> is the first).</summary>
    public const char Pipe = '6';

    /// <summary>PAX records about the next entry.</summary>
    public const char ExtendedHeader = 'x';

    /// <summary>PAX records about every entry after it.</summary>
    public const char GlobalHeader = 'g';

    /// <summary>GNU tar's long path of the next entry.</summary>
    public const char GnuLongPath = 'L';

    /// <summary>GNU tar's long link target of the next entry.</summary>
    public const char GnuLongLink = 'K';

    /// <summary>A file with holes in GNU tar's old format.</summary>
    public const char GnuSparse = 'S';

    /// <summary>Whether an entry of a type says something about other entries, in its data.</summary>
    /// <param name="type">The type.</param>
    public static bool IsMetadata(char type) => "xgLK".Contains(type);

    /// <summary>Whether an entry of a type never has data, whatever its size field says.</summary>
    /// <param name="type">The type.</param>
    public static bool HasNoData(char type) => type is >= HardLink and <= Pipe;
}
