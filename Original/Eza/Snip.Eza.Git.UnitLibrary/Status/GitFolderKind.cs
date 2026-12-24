namespace Snip.Eza.Git.Status;

/// <summary>How git looks at one directory of a working tree, which decides the status of what is in it.</summary>
internal enum GitFolderKind
{
    /// <summary>git goes through its entries one by one: it holds a tracked path, or nothing ignores it.</summary>
    Entered,

    /// <summary>git ignores it whole, and everything below it.</summary>
    Ignored,

    /// <summary>A submodule, or an untracked repository of its own: git sees the directory and nothing below it.</summary>
    Opaque,
}
