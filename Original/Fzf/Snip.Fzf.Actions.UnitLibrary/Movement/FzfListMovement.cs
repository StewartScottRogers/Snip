using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Movement;

/// <summary>
/// The moves the movement actions share, translated from fzf 0.76.0's <c>vmove</c> and the <c>doAction</c> branches
/// of <c>src/terminal.go</c>. A direction of +1 is Up in the default layout, towards the next entry.
/// </summary>
internal sealed class FzfListMovement
{
    private FzfListMovement(FzfActionContext context)
    {
        Selection = context.Get<FzfSelection>();
        Settings = context.Get<FzfMovementSettings>();
        Context = context;
    }

    public FzfSelection Selection { get; }

    public FzfMovementSettings Settings { get; }

    public FzfActionContext Context { get; }

    public IFzfListViewport Viewport => Context.Get<IFzfListViewport>();

    public static FzfListMovement From(FzfActionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return new FzfListMovement(context);
    }

    // fzf's vmove: a layout listing from the top down turns the move around; --cycle wraps only when allowed.
    public bool Move(int direction, bool allowCycle) =>
        Selection.MoveCursor(Settings.ListsTopDown ? -direction : direction, Settings.Cycle && allowCycle);

    // fzf's vset followed by constrain, as first, last and pos do.
    public void SetAndConstrain(int position)
    {
        Selection.SetCursor(position);
        Constrain();
    }

    public void Constrain() => FzfListConstraint.Apply(Selection, Viewport, Settings.ScrollOff);

    // up-match and down-match in raw mode: on to the next match, or back where it was when there is none that way.
    public void MoveToMatch(int direction)
    {
        IFzfRawList raw = Context.Get<IFzfRawList>();
        if (!raw.IsRaw)
        {
            Move(direction, allowCycle: true);
        }
        else if (raw.BestMatch is not null)
        {
            MoveToNextMatch(raw, direction);
        }
    }

    // prev-selected and next-selected: the nearest marked entry that way, wrapping around the list.
    public void MoveToMarked(bool next)
    {
        if (Selection.MarkedCount == 0)
        {
            return;
        }

        int total = Selection.Results.Count;
        bool towardsStart = next != Settings.ListsTopDown;
        for (int step = 1; step < total; step++)
        {
            int position = towardsStart ? (Selection.Cursor - step + total) % total : (Selection.Cursor + step) % total;
            if (Selection.IsMarked(Selection.Results.Items[position].Index))
            {
                Selection.SetCursor(position);
                return;
            }
        }
    }

    // Some item matches, so the list is not empty: steps until the cursor is on a match, at most once round the list.
    private void MoveToNextMatch(IFzfRawList raw, int direction)
    {
        int previous = Selection.Cursor;
        for (int step = 0; step < Selection.Results.Count && Move(direction, allowCycle: true) && !IsCurrentMatch(raw); step++)
        {
        }

        if (!IsCurrentMatch(raw))
        {
            Selection.SetCursor(previous);
        }
    }

    private bool IsCurrentMatch(IFzfRawList raw) => raw.IsMatch(Selection.Results.Items[Selection.Cursor].Index);
}
