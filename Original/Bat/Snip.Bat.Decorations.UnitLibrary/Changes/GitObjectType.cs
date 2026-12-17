namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// The four kinds of Git object, numbered as a pack numbers them.
/// </summary>
public enum GitObjectType
{
    /// <summary>A commit.</summary>
    Commit = 1,

    /// <summary>A tree.</summary>
    Tree = 2,

    /// <summary>A file's content.</summary>
    Blob = 3,

    /// <summary>An annotated tag.</summary>
    Tag = 4,
}
