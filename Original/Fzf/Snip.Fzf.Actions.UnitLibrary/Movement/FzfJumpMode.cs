namespace Snip.Fzf.Actions.Movement;

/// <summary>Whether the list shows jump labels, and what typing one does (fzf's <c>jumping</c>).</summary>
public enum FzfJumpMode
{
    /// <summary>No labels are shown.</summary>
    Disabled,

    /// <summary>Labels are shown; typing one moves the cursor to its entry (<c>jump</c>).</summary>
    Enabled,

    /// <summary>Labels are shown; typing one moves the cursor to its entry and accepts it (<c>jump-accept</c>).</summary>
    AcceptEnabled,
}
