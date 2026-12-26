namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// Names for the actions fzf 0.76.0's default keymap binds that <c>--bind</c> cannot name (<c>actToggleDown</c>,
/// <c>actToggleUp</c>, <c>actClick</c>, <c>actSigStop</c> in <c>src/terminal.go</c>). None is a name <c>--bind</c>
/// accepts, so a user binding never reaches one; the groups that implement them register them by these names.
/// </summary>
public static class FzfInternalActionNames
{
    /// <summary>
    /// <c>tab</c>'s default: with <c>--multi</c> and a match, toggles the current item and moves down; otherwise
    /// nothing. The <c>toggle-down</c> of <c>--bind</c> is <c>toggle</c> then <c>down</c>, without that condition.
    /// </summary>
    public const string MultiToggleDown = "multi-toggle-down";

    /// <summary><c>shift-tab</c>'s default: as <see cref="MultiToggleDown"/>, moving up.</summary>
    public const string MultiToggleUp = "multi-toggle-up";

    /// <summary>
    /// <c>left-click</c>'s default (fzf's <c>actClick</c>). It does nothing: the mouse handler moves the cursor to the clicked item
    /// before it runs any click binding.
    /// </summary>
    public const string Click = "click";

    /// <summary><c>ctrl-z</c>'s default off Windows: suspends fzf with <c>SIGTSTP</c> (fzf's <c>actSigStop</c>).</summary>
    public const string SignalStop = "sigstop";
}
