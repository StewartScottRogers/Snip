namespace Snip.Eza.Git.Objects;

/// <summary>The four kinds of object git stores, numbered as a pack file numbers them.</summary>
public enum GitObjectType
{
    /// <summary>A commit: its tree, parents, author and message.</summary>
    Commit = 1,

    /// <summary>A tree: one directory's entries.</summary>
    Tree = 2,

    /// <summary>A blob: one file's bytes.</summary>
    Blob = 3,

    /// <summary>An annotated tag.</summary>
    Tag = 4,
}
