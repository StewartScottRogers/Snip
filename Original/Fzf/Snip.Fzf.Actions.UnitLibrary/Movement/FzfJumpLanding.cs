namespace Snip.Fzf.Actions.Movement;

/// <summary>What the key typed in jump mode did; the finder then runs the <c>jump</c> or <c>jump-cancel</c> event's actions.</summary>
public enum FzfJumpLanding
{
    /// <summary>The key was no label of a visible entry: the cursor stays and <c>jump-cancel</c> is raised.</summary>
    Cancelled,

    /// <summary>The cursor moved to the labelled entry and <c>jump</c> is raised.</summary>
    Jumped,

    /// <summary>The cursor moved to the labelled entry, <c>jump</c> is raised and the finder accepts (<c>jump-accept</c>).</summary>
    JumpedToAccept,
}
