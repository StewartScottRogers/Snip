using System.Text;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// The jump mode <c>jump</c> and <c>jump-accept</c> turn on, and what the next key does in it, translated from the
/// jump branch of fzf 0.76.0's event loop (<c>src/terminal.go</c>). The finder provides one through
/// <c>FzfActionContext</c>, draws labels while <see cref="Mode"/> is on, and hands it the next key with <see cref="Land"/>.
/// </summary>
public sealed class FzfJumpState
{
    /// <summary>Gets or sets whether labels are shown and what typing one does.</summary>
    public FzfJumpMode Mode { get; set; }

    /// <summary>
    /// Ends jump mode with the key typed: a label of a visible entry (the first label for the entry at the scroll
    /// offset) moves the cursor there; anything else leaves it. Measured with fzf 0.76.0 under <c>script</c> in WSL
    /// (2026-12-18, <c>seq 20</c>, 8 list lines): nine Up then <c>jump</c> and <c>s</c> accepts <c>7</c>.
    /// </summary>
    /// <param name="character">The character typed, or <see langword="null"/> for a key that types none.</param>
    /// <param name="settings">The <c>--jump-labels</c>.</param>
    /// <param name="selection">The cursor.</param>
    /// <param name="viewport">The scroll offset and page size.</param>
    /// <returns>What the key did.</returns>
    public FzfJumpLanding Land(Rune? character, FzfMovementSettings settings, FzfSelection selection, IFzfListViewport viewport)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(viewport);
        FzfJumpMode mode = Mode;
        Mode = FzfJumpMode.Disabled;
        int label = character is Rune typed ? settings.JumpLabels.IndexOf(typed.ToString(), StringComparison.Ordinal) : -1;
        if (label < 0 || label >= viewport.MaxItems || label >= selection.Results.Count)
        {
            return FzfJumpLanding.Cancelled;
        }

        selection.SetCursor(label + viewport.Offset);
        return mode == FzfJumpMode.AcceptEnabled ? FzfJumpLanding.JumpedToAccept : FzfJumpLanding.Jumped;
    }
}
