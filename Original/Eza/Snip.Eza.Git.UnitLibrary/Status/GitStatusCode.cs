namespace Snip.Eza.Git.Status;

/// <summary>
/// One column of eza's two-character --git status. The values run from the lowest rank to the highest, the order in
/// which a directory takes the status of the files under it: New outranks Modified, which outranks Deleted, then
/// TypeChange, then Conflicted. Ignored never passes to a directory.
/// </summary>
public enum GitStatusCode
{
    /// <summary>No change, shown as "-".</summary>
    Unmodified,

    /// <summary>An unresolved merge conflict, shown as "U" in the unstaged column.</summary>
    Conflicted,

    /// <summary>The entry changed between a file, a symbolic link and a submodule, shown as "T".</summary>
    TypeChange,

    /// <summary>The entry is gone, shown as "D".</summary>
    Deleted,

    /// <summary>The entry's content or mode changed, shown as "M".</summary>
    Modified,

    /// <summary>The entry is new: staged when only the index has it, untracked when only the working tree has it; shown as "N".</summary>
    New,

    /// <summary>The untracked entry is ignored by git's ignore files, shown as "I" in the unstaged column.</summary>
    Ignored,
}
