namespace Snip.Eza.Sorting;

/// <summary>The field <c>-s</c>/<c>--sort</c> orders entries by.</summary>
public enum SortField
{
    /// <summary><c>name</c> (the default): natural order, case-insensitive.</summary>
    Name,

    /// <summary><c>Name</c>: natural order, case-sensitive.</summary>
    NameCaseSensitive,

    /// <summary><c>.name</c>: as <c>name</c>, ignoring one leading dot.</summary>
    NameIgnoringLeadingDot,

    /// <summary><c>.Name</c>: as <c>Name</c>, ignoring one leading dot.</summary>
    NameCaseSensitiveIgnoringLeadingDot,

    /// <summary><c>size</c>: smallest first, by the entry's own length.</summary>
    Size,

    /// <summary><c>ext</c>: by extension, then by <c>name</c>.</summary>
    Extension,

    /// <summary><c>Ext</c>: by extension, then by <c>Name</c>.</summary>
    ExtensionCaseSensitive,

    /// <summary><c>date</c> (also <c>modified</c>): oldest modification first.</summary>
    Modified,

    /// <summary><c>age</c>: newest modification first.</summary>
    Age,

    /// <summary><c>changed</c>: oldest metadata change first.</summary>
    Changed,

    /// <summary><c>accessed</c>: oldest access first.</summary>
    Accessed,

    /// <summary><c>created</c>: oldest creation first.</summary>
    Created,

    /// <summary><c>type</c>: directories, then files, then symbolic links, each by <c>Name</c>.</summary>
    Type,

    /// <summary><c>inode</c>: lowest inode number first; entries with the same inode keep the order the directory gave. eza takes it on Linux, not on Windows.</summary>
    Inode,

    /// <summary><c>none</c>: the order the directory gave.</summary>
    None,
}
