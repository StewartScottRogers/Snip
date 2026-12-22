using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// Whether fzf's <c>wait</c> action is waiting for a search, and the actions to run once the search is over
/// (<c>blockWait</c>, <c>unblockWait</c> and <c>cancelWait</c> in fzf 0.76.0's <c>src/terminal.go</c>, MIT).
/// </summary>
internal sealed class FzfWait
{
    private List<FzfBoundAction> heldBack = [];

    /// <summary>Whether a search is awaited.</summary>
    public bool IsWaiting { get; private set; }

    /// <summary>Starts waiting, with no action held back yet.</summary>
    public void Start()
    {
        IsWaiting = true;
        heldBack = [];
    }

    /// <summary>Adds <paramref name="actions"/> after those already held back.</summary>
    /// <param name="actions">The actions.</param>
    public void HoldBack(IEnumerable<FzfBoundAction> actions) => heldBack.AddRange(actions);

    /// <summary>Stops waiting and keeps the actions held back for <see cref="TakeDueActions"/>.</summary>
    /// <returns>Whether any action is held back.</returns>
    public bool Finish()
    {
        IsWaiting = false;
        return heldBack.Count > 0;
    }

    /// <summary>Stops waiting and discards the actions held back.</summary>
    public void Cancel()
    {
        IsWaiting = false;
        heldBack = [];
    }

    /// <summary>Hands over the actions held back, once.</summary>
    /// <returns>The actions; none while waiting.</returns>
    public IReadOnlyList<FzfBoundAction> TakeDueActions()
    {
        if (IsWaiting)
        {
            return [];
        }

        List<FzfBoundAction> due = heldBack;
        heldBack = [];
        return due;
    }
}
