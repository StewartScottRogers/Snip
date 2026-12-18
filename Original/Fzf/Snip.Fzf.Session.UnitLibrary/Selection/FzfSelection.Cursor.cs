namespace Snip.Fzf.Session.Selection;

/// <content>The cursor's moves (fzf's <c>vmove</c> and <c>vset</c>).</content>
public sealed partial class FzfSelection
{
    /// <summary>
    /// Moves the cursor by <paramref name="offset"/> entries, +1 towards the next entry (Up in the default layout, which
    /// the caller turns around for other layouts). Past either end it stops, unless <paramref name="cycle"/> is on and it
    /// is already at that end, when it wraps to the other (<c>--cycle</c>).
    /// </summary>
    /// <param name="offset">How many entries to move.</param>
    /// <param name="cycle">Whether wrapping is allowed for this move.</param>
    /// <returns><see langword="true"/> when the cursor reached the position asked for.</returns>
    public bool MoveCursor(int offset, bool cycle)
    {
        int destination = Cursor + offset;
        return SetCursor(cycle ? Wrapped(destination) : destination);
    }

    /// <summary>Puts the cursor on an entry, kept within the list (fzf's <c>vset</c>).</summary>
    /// <param name="position">The entry's position.</param>
    /// <returns><see langword="true"/> when <paramref name="position"/> was within the list.</returns>
    public bool SetCursor(int position)
    {
        int constrained = Constrain(position, 0, Results.Count - 1);
        Cursor = Math.Max(0, constrained);
        return constrained == position;
    }

    // --cycle: a move past the last entry from the last wraps to the first, and past the first from the first to the last.
    private int Wrapped(int destination)
    {
        int last = Results.Count - 1;
        if (destination > last && Cursor == last)
        {
            return 0;
        }

        return destination < 0 && Cursor == 0 ? last : destination;
    }
}
