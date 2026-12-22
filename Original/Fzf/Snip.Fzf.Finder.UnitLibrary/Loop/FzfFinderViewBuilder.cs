using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Render.ListAdvanced;
using Snip.Fzf.Render.Sections;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>Reads what the screen shows off the finder's state.</summary>
/// <param name="session">The finder's state.</param>
internal sealed class FzfFinderViewBuilder(FzfFinderSession session)
{
    private readonly FzfListEntries entries = new(session.Options);
    private readonly bool togglesSort = session.Bindings.Bindings.Any(binding => binding.Actions.Any(IsToggleSort));
    private FzfAdvancedListView list = new([], -1);

    /// <summary>What the screen shows now, scrolled so that the cursor is on it.</summary>
    /// <param name="queryScroll">How far a long query was scrolled on the last screen.</param>
    /// <param name="isWaiting">Whether <c>wait</c> has waited long enough to show it.</param>
    /// <returns>The view.</returns>
    public FzfFinderView Build(int queryScroll, bool isWaiting)
    {
        FzfSelection selection = session.Selection;

        // While the cursor waits for its tracked item, fzf leaves the list as it was.
        if (!selection.IsTrackBlocked)
        {
            FzfListConstraint.Apply(selection, session.Display, session.Services.Get<FzfMovementSettings>().ScrollOff);
            StopTrackingAnItemLeft(selection);
            list = ListOf(selection);
        }

        FzfInputView input = new(session.Query.Query, session.Query.Editor.Cursor)
        {
            HorizontalOffset = queryScroll,
            IsSearchDisabled = session.Search.IsSearchPaused,
            IsBlocked = selection.IsTrackBlocked || isWaiting,
        };
        FzfHeaderView header = new(session.Display.Look.Header, [.. session.Candidates.Snapshot.Header.Select(entries.Plain)]);
        return new FzfFinderView(input, InfoOf(selection) with { IsWaiting = isWaiting }, list, header, ShowsCursor: !selection.IsTrackBlocked && !isWaiting);
    }

    private static bool IsToggleSort(FzfBoundAction action) => action.Name == "toggle-sort";

    // track-current follows one item: as soon as the cursor is on another, fzf's next drawing of the list turns it off.
    private static void StopTrackingAnItemLeft(FzfSelection selection)
    {
        if (selection.Tracking.ItemIndex is int tracked && selection.Current?.Index != tracked)
        {
            selection.UntrackCurrent();
        }
    }

    private FzfAdvancedListView ListOf(FzfSelection selection)
    {
        FzfFinderDisplay display = session.Display;
        entries.Nth = session.Search.Nth;
        FzfAdvancedListItem[] visible =
        [
            .. selection.Results.Items.Skip(display.Offset).Take(display.MaxItems)
                .Select(matched => entries.Of(matched, selection.IsMarked(matched.Index), display.Look.List) with { IsMatched = !display.Look.List.Raw || session.List.IsMatch(matched.Index) }),
        ];
        return new FzfAdvancedListView(visible, selection.Cursor - display.Offset)
        {
            NthCoversWholeLine = entries.NthCoversWholeLine,
            HasRightNeighbour = display.Layout.ScrollbarColumns > 0,
            TotalResults = selection.Results.Count,
            ScrollOffset = display.Offset,
            AverageLines = display.AverageLines,
            IsJumping = session.Jump.Mode != FzfJumpMode.Disabled,
        };
    }

    private FzfInfoView InfoOf(FzfSelection selection) => new(selection.MatchedCount, session.Candidates.Count)
    {
        MultiLimit = selection.Multi,
        SelectedCount = selection.MarkedCount,
        Sort = SortIndicator(),
        Track = TrackIndicator(selection.Tracking),
        IsTrackBlocked = selection.IsTrackBlocked,
        IsReading = session.Candidates.IsReading,
        FailedCommand = session.Candidates.FailedCommand,
    };

    private FzfSortIndicator SortIndicator()
    {
        if (!togglesSort)
        {
            return FzfSortIndicator.None;
        }

        return session.Search.IsSorted ? FzfSortIndicator.Sorted : FzfSortIndicator.Unsorted;
    }

    private static FzfTrackIndicator TrackIndicator(FzfTracking tracking)
    {
        if (tracking.IsDisabled)
        {
            return FzfTrackIndicator.None;
        }

        return tracking.IsGlobal ? FzfTrackIndicator.Global : FzfTrackIndicator.Current;
    }
}
