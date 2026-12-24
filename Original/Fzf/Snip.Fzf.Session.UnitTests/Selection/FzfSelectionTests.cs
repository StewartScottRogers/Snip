using Snip.Fzf.Options;
using Snip.Fzf.Query;
using Snip.Fzf.Session.Matching;

namespace Snip.Fzf.Session.Selection;

// Cursor, marks and --track measured with the pinned fzf 0.76.0 under a pseudo-terminal (script in WSL, 40 by 12,
// keys fed after fixed waits, the accepted item read from standard output) on 2026-12-18. Input "xa ya za a": the empty
// query lists it in input order with xa at the cursor; the query "a" ranks it "a xa ya za". Up moves to the next entry.
[TestClass]
public sealed class FzfSelectionTests
{
    private const string InputOrder = "xa|ya|za|a";
    private const string RankedForA = "a|xa|ya|za";
    private static readonly FzfSelectionSettings Multi = new() { Multi = int.MaxValue };
    private readonly SelectionFixture fixture = new("xa", "ya", "za", "a");

    [TestMethod]
    public void ApplyResults_QueryChangedWithoutTrack_KeepsTheCursorPosition()
    {
        // fzf: Up Up then "a" accepts ya.
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);
        selection.SetCursor(2);

        selection.ApplyResults(fixture.Result(RankedForA));

        Assert.AreEqual(2, selection.Cursor);
        Assert.AreEqual("ya", selection.Current!.Item.MatchText);
    }

    [TestMethod]
    public void ApplyResults_QueryChangedUnderTrack_FollowsTheItem()
    {
        // fzf --track: Up Up then "a" accepts za; --track --id-nth=1 does the same.
        FzfSelection selection = Over(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] }, InputOrder);
        selection.SetCursor(2);

        selection.ApplyResults(fixture.Result(RankedForA));

        Assert.AreEqual(3, selection.Cursor);
        Assert.AreEqual("za", selection.Current!.Item.MatchText);
        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void ApplyResults_TrackedItemLeavesTheResults_KeepsThePositionWithinTheListAndTracking()
    {
        // fzf --track: Up Up, "x", Backspace accepts xa.
        FzfSelection selection = Over(new FzfSelectionSettings { Track = true }, InputOrder);
        selection.SetCursor(2);

        selection.ApplyResults(fixture.Result("xa"));
        selection.ApplyResults(fixture.Result(InputOrder, isSorted: false));

        Assert.AreEqual("xa", selection.Current!.Item.MatchText);
        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void ApplyResults_ListShrinksPastTheCursor_ClampsTheCursorForGood()
    {
        // fzf: Up Up Up, "z" accepts za; Up Up Up, "y", Backspace accepts xa.
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);
        selection.SetCursor(3);

        selection.ApplyResults(fixture.Result("ya"));
        selection.ApplyResults(fixture.Result(InputOrder, isSorted: false));

        Assert.AreEqual(0, selection.Cursor);
        Assert.AreEqual("xa", selection.Current!.Item.MatchText);
    }

    [TestMethod]
    public void ApplyResults_TrackCurrentItemLeavesTheResults_EndsTracking()
    {
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);
        selection.SetCursor(2);
        selection.TrackCurrent();

        selection.ApplyResults(fixture.Result(RankedForA));
        int followed = selection.Cursor;
        selection.ApplyResults(fixture.Result("xa|ya"));

        Assert.AreEqual(3, followed);
        Assert.IsTrue(selection.Tracking.IsDisabled);
        Assert.AreEqual(1, selection.Cursor);
    }

    [TestMethod]
    [DataRow(true, "a|xa", "a")]
    [DataRow(false, "za|ya", "ya")]
    public void ApplyResults_TrackFromAnEmptyList_StartsFromTheFirstEntry(bool isSorted, string order, string expected)
    {
        // fzf's Merger.First: the best match when ranked, otherwise the earliest item read.
        FzfSelection selection = Over(new FzfSelectionSettings { Track = true }, string.Empty);

        selection.ApplyResults(fixture.Result(order, isSorted));

        Assert.AreEqual(expected, selection.Current!.Item.MatchText);
    }

    [TestMethod]
    public void ApplyResults_TrackFromAnEmptyListToAnEmptyList_StaysAtTheTop()
    {
        FzfSelection selection = Over(new FzfSelectionSettings { Track = true }, string.Empty);

        selection.ApplyResults(fixture.Result(string.Empty));

        Assert.AreEqual(0, selection.Cursor);
        Assert.IsNull(selection.Current);
    }

    [TestMethod]
    [DataRow(1, 1, true)]
    [DataRow(9, 3, false)]
    [DataRow(-1, 0, false)]
    public void SetCursor_Position_KeepsTheCursorWithinTheList(int position, int expected, bool reached)
    {
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);

        bool moved = selection.SetCursor(position);

        Assert.AreEqual(reached, moved);
        Assert.AreEqual(expected, selection.Cursor);
    }

    [TestMethod]
    public void SetCursor_EmptyList_StaysAtTheTopAndReportsNoEntry()
    {
        FzfSelection selection = new(new FzfSelectionSettings());

        bool moved = selection.SetCursor(0);

        Assert.IsFalse(moved);
        Assert.AreEqual(0, selection.Cursor);
        Assert.IsNull(selection.Current);
    }

    [TestMethod]
    [DataRow(0, 6, false, 3, false)]
    [DataRow(0, -2, false, 0, false)]
    [DataRow(1, 1, false, 2, true)]
    [DataRow(3, 1, true, 0, true)]
    [DataRow(0, -1, true, 3, true)]
    [DataRow(2, 2, true, 3, false)]
    [DataRow(1, -2, true, 0, false)]
    public void MoveCursor_Offset_StopsAtTheEndsOrWrapsUnderCycle(int start, int offset, bool cycle, int expected, bool reached)
    {
        // fzf: six Ups accept a; two Downs accept xa; --cycle: four Ups accept xa, one Down accepts a.
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);
        selection.SetCursor(start);

        bool moved = selection.MoveCursor(offset, cycle);

        Assert.AreEqual(reached, moved);
        Assert.AreEqual(expected, selection.Cursor);
    }

    [TestMethod]
    public void Toggle_MultiTwo_MarksAtMostTwoItems()
    {
        // fzf -m2 --bind tab:toggle+up: three Tabs then Enter print xa and ya.
        FzfSelection selection = Over(new FzfSelectionSettings { Multi = 2 }, InputOrder);

        List<bool> toggled = [];
        for (int step = 0; step < 3; step++)
        {
            toggled.Add(selection.ToggleCurrent());
            selection.MoveCursor(1, cycle: false);
        }

        CollectionAssert.AreEqual(new[] { true, true, false }, toggled);
        CollectionAssert.AreEqual(new[] { "xa", "ya" }, Names(selection));
        Assert.AreEqual(2, selection.MarkedCount);
        Assert.IsFalse(selection.Select(fixture.Item("xa")));
    }

    [TestMethod]
    public void SelectAll_MultiTwo_MarksTheFirstTwoMatches()
    {
        // fzf -m2 --bind ctrl-a:select-all prints xa and ya.
        FzfSelection selection = Over(new FzfSelectionSettings { Multi = 2 }, InputOrder);

        bool applied = selection.SelectAll();

        Assert.IsTrue(applied);
        CollectionAssert.AreEqual(new[] { "xa", "ya" }, Names(selection));
    }

    [TestMethod]
    public void ApplyResults_MarkedItemNoLongerMatches_KeepsTheMark()
    {
        // fzf -m: Tab, "z", Enter prints xa.
        FzfSelection selection = Over(Multi, InputOrder);
        selection.ToggleCurrent();

        selection.ApplyResults(fixture.Result("za"));

        Assert.IsTrue(selection.IsMarked(0));
        CollectionAssert.AreEqual(new[] { "xa" }, Names(selection));
        Assert.AreEqual(1, selection.MatchedCount);
        Assert.AreEqual(4, selection.TotalCount);
        Assert.AreEqual(1, selection.MarkedCount);
    }

    [TestMethod]
    public void SelectAll_UnderAQuery_MarksOnlyTheMatches()
    {
        // fzf -m: "y", select-all, Backspace, Enter prints ya.
        FzfSelection selection = Over(Multi, "ya");

        selection.SelectAll();
        selection.ApplyResults(fixture.Result(InputOrder, isSorted: false));

        CollectionAssert.AreEqual(new[] { "ya" }, Names(selection));
    }

    [TestMethod]
    public void DeselectAll_UnderAQuery_UnmarksOnlyTheMatches()
    {
        // fzf -m: select-all, "y", deselect-all, Backspace, Enter prints xa, za, a.
        FzfSelection selection = Over(Multi, InputOrder);
        selection.SelectAll();
        selection.ApplyResults(fixture.Result("ya"));

        bool applied = selection.DeselectAll();

        Assert.IsTrue(applied);
        CollectionAssert.AreEqual(new[] { "xa", "za", "a" }, Names(selection));
    }

    [TestMethod]
    [DataRow(int.MaxValue, "ya|za|a")]
    [DataRow(2, "ya|za")]
    public void ToggleAll_SomeMarked_UnmarksThemAndMarksTheOthersUpToTheLimit(int multi, string expected)
    {
        FzfSelection selection = Over(new FzfSelectionSettings { Multi = multi }, InputOrder);
        selection.ToggleCurrent();

        bool applied = selection.ToggleAll();

        Assert.IsTrue(applied);
        CollectionAssert.AreEqual(expected.Split('|'), Names(selection));
    }

    [TestMethod]
    public void Toggle_MarkedItem_UnmarksIt()
    {
        FzfSelection selection = Over(Multi, InputOrder);
        selection.Select(fixture.Item("za"));
        selection.Select(fixture.Item("za"));

        bool toggled = selection.Toggle(fixture.Item("za"));

        Assert.IsTrue(toggled);
        Assert.AreEqual(0, selection.MarkedCount);
        Assert.IsFalse(selection.Deselect(fixture.Item("za")));
    }

    [TestMethod]
    public void ClearMarks_Marked_UnmarksEveryItem()
    {
        FzfSelection selection = Over(Multi, InputOrder);
        selection.SelectAll();
        selection.ApplyResults(fixture.Result("a"));

        bool applied = selection.ClearMarks();

        Assert.IsTrue(applied);
        Assert.IsEmpty(selection.Marks);
    }

    [TestMethod]
    public void MarkActions_WithoutMulti_DoNothing()
    {
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);

        bool[] applied = [selection.ToggleCurrent(), selection.SelectAll(), selection.DeselectAll(), selection.ToggleAll(), selection.ClearMarks(), selection.Select(fixture.Item("xa"))];

        Assert.IsTrue(applied.All(result => !result));
        Assert.AreEqual(0, selection.MarkedCount);
    }

    [TestMethod]
    public void ToggleCurrent_EmptyList_DoesNothing()
    {
        FzfSelection selection = new(Multi);

        Assert.IsFalse(selection.ToggleCurrent());
    }

    [TestMethod]
    public void ApplyResults_TailDroppedMarkedItems_DropsTheirMarks()
    {
        FzfSelection selection = Over(Multi, InputOrder);
        selection.SelectAll();

        selection.ApplyResults(fixture.Result("za|a", firstKeptIndex: 2));

        CollectionAssert.AreEqual(new[] { "za", "a" }, Names(selection));
    }

    [TestMethod]
    public void ApplyResults_Reload_ClearsTheMarks()
    {
        FzfSelection selection = Over(Multi with { IdNth = [new FzfFieldRange(1, 1)] }, InputOrder);
        selection.SelectAll();
        selection.BeginReload(sync: false);

        selection.ApplyResults(fixture.Result(InputOrder, revision: new FzfRevision(1, 0)));

        Assert.AreEqual(0, selection.MarkedCount);
    }

    [TestMethod]
    public void ApplyResults_ReloadSyncWithIdNth_RestoresTheCursorAndMarksByKeyOnceEveryRecordIsRead()
    {
        SelectionFixture before = new("id1 apple", "id2 banana", "id3 cherry");
        SelectionFixture after = new("id0 new", "id3 cherry2", "id2 banana2");
        FzfSelection selection = new(new FzfSelectionSettings { Multi = int.MaxValue, Track = true, IdNth = [new FzfFieldRange(1, 1)] });
        selection.ApplyResults(before.Result("id1 apple|id2 banana|id3 cherry"));
        selection.Select(before.Item("id3 cherry"));
        selection.Select(before.Item("id1 apple"));
        selection.SetCursor(1);

        selection.BeginReload(sync: true);
        bool blockedAtStart = selection.IsTrackBlocked;
        selection.ApplyResults(after.Result("id0 new|id3 cherry2", isFinal: false, revision: new FzfRevision(1, 0)));
        (bool blockedWhileReading, int marksWhileReading) = (selection.IsTrackBlocked, selection.MarkedCount);
        selection.ApplyResults(after.Result("id0 new|id3 cherry2|id2 banana2", revision: new FzfRevision(1, 0)));

        Assert.IsTrue(blockedAtStart);
        Assert.IsTrue(blockedWhileReading);
        Assert.AreEqual(0, marksWhileReading);
        Assert.IsFalse(selection.IsTrackBlocked);
        Assert.AreEqual("id2 banana2", selection.Current!.Item.MatchText);
        CollectionAssert.AreEqual(new[] { "id3 cherry2" }, Names(selection));
    }

    [TestMethod]
    public void ApplyResults_ReloadWithIdNth_FindsTheItemWhileReadingAndUpdatesTrackCurrent()
    {
        SelectionFixture before = new("k1 a", "k2 b");
        SelectionFixture after = new("k2 c", "k1 d");
        FzfSelection selection = new(new FzfSelectionSettings { IdNth = [new FzfFieldRange(1, 1)] });
        selection.ApplyResults(before.Result("k1 a|k2 b"));
        selection.SetCursor(1);
        selection.TrackCurrent();

        selection.BeginReload(sync: false);
        selection.ApplyResults(after.Result("k1 d", isFinal: false, revision: new FzfRevision(1, 0)));
        bool blockedWhileMissing = selection.IsTrackBlocked;
        selection.ApplyResults(after.Result("k1 d|k2 c", isFinal: false, revision: new FzfRevision(1, 0)));

        Assert.IsTrue(blockedWhileMissing);
        Assert.IsFalse(selection.IsTrackBlocked);
        Assert.AreEqual(1, selection.Cursor);
        Assert.AreEqual(new FzfTracking(true, 0), selection.Tracking);
    }

    [TestMethod]
    public void ApplyResults_OfASearchFromBeforeTheReload_KeepsLookingForTheKey()
    {
        SelectionFixture before = new("k1 a", "k2 b");
        SelectionFixture after = new("k3 c", "k2 d");
        FzfSelection selection = new(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] });
        selection.ApplyResults(before.Result("k1 a|k2 b"));
        selection.SetCursor(1);

        selection.BeginReload(sync: false);
        selection.ApplyResults(before.Result("k2 b"), endsReload: false);
        bool blockedByOldItems = selection.IsTrackBlocked;
        selection.ApplyResults(after.Result("k3 c|k2 d", revision: new FzfRevision(1, 0)));

        Assert.IsTrue(blockedByOldItems);
        Assert.IsFalse(selection.IsTrackBlocked);
        Assert.AreEqual(1, selection.Cursor);
    }

    [TestMethod]
    public void ApplyResults_ReloadFinishedWithoutTheKey_StopsLooking()
    {
        SelectionFixture before = new("k1 a", "k2 b");
        FzfSelection selection = new(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] });
        selection.ApplyResults(before.Result("k1 a|k2 b"));
        selection.SetCursor(1);

        selection.BeginReload(sync: false);
        selection.ApplyResults(new SelectionFixture("k9 z").Result("k9 z", revision: new FzfRevision(1, 0)));

        Assert.IsFalse(selection.IsTrackBlocked);
        Assert.AreEqual(0, selection.Cursor);
        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void ApplyResults_AnsiIdNth_ComparesKeysWithoutColourCodes()
    {
        SelectionFixture before = new("\u001b[31mk1\u001b[0m a", "k2 b");
        SelectionFixture after = new("k2 c", "k1 d");
        FzfSelection selection = new(new FzfSelectionSettings { Track = true, Ansi = true, IdNth = [new FzfFieldRange(1, 1)], Delimiter = FzfFieldDelimiter.FromOption(" ") });
        selection.ApplyResults(before.Result("\u001b[31mk1\u001b[0m a|k2 b"));

        selection.BeginReload(sync: false);
        selection.ApplyResults(after.Result("k2 c|k1 d", revision: new FzfRevision(1, 0)));

        Assert.AreEqual("k1 d", selection.Current!.Item.MatchText);
    }

    [TestMethod]
    public void UnblockTrack_DuringAReload_StopsWaitingAndKeepsTracking()
    {
        FzfSelection selection = Over(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] }, InputOrder);
        selection.BeginReload(sync: true);
        bool blockedBefore = selection.IsTrackBlocked;

        selection.UnblockTrack();

        Assert.IsTrue(blockedBefore);
        Assert.IsFalse(selection.IsTrackBlocked);
        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void BeginReload_WithoutIdNthOrTracking_DoesNotWaitForAKey()
    {
        FzfSelection withoutIdNth = Over(new FzfSelectionSettings { Track = true }, InputOrder);
        FzfSelection untracked = Over(new FzfSelectionSettings { IdNth = [new FzfFieldRange(1, 1)] }, InputOrder);
        FzfSelection empty = new(new FzfSelectionSettings { Track = true, IdNth = [new FzfFieldRange(1, 1)] });

        withoutIdNth.BeginReload(sync: true);
        untracked.BeginReload(sync: true);
        empty.BeginReload(sync: true);

        Assert.IsFalse(withoutIdNth.IsTrackBlocked);
        Assert.IsFalse(untracked.IsTrackBlocked);
        Assert.IsFalse(empty.IsTrackBlocked);
    }

    [TestMethod]
    public void ToggleTrack_EachState_TogglesTrackAndLeavesTrackCurrent()
    {
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);

        selection.ToggleTrack();
        FzfTracking on = selection.Tracking;
        selection.ToggleTrack();
        FzfTracking off = selection.Tracking;
        selection.TrackCurrent();
        selection.ToggleTrack();

        Assert.IsTrue(on.IsGlobal);
        Assert.IsTrue(off.IsDisabled);
        Assert.IsTrue(selection.Tracking.IsCurrent);
    }

    [TestMethod]
    public void ToggleTrackCurrent_EachState_TogglesTrackCurrentAndLeavesTrack()
    {
        FzfSelection selection = Over(new FzfSelectionSettings(), InputOrder);
        selection.SetCursor(1);

        selection.ToggleTrackCurrent();
        FzfTracking on = selection.Tracking;
        selection.ToggleTrackCurrent();
        FzfTracking off = selection.Tracking;
        selection.ToggleTrack();
        selection.ToggleTrackCurrent();

        Assert.AreEqual(FzfTracking.Current(1), on);
        Assert.IsTrue(off.IsDisabled);
        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void ToggleTrackCurrent_EmptyList_TurnsTrackOn()
    {
        FzfSelection selection = new(new FzfSelectionSettings());

        selection.ToggleTrackCurrent();

        Assert.IsTrue(selection.Tracking.IsGlobal);
    }

    [TestMethod]
    public void TrackCurrent_UnderTrackOrOnAnEmptyList_LeavesTrackOn()
    {
        FzfSelection tracked = Over(new FzfSelectionSettings { Track = true }, InputOrder);
        FzfSelection empty = new(new FzfSelectionSettings());

        tracked.TrackCurrent();
        empty.TrackCurrent();

        Assert.IsTrue(tracked.Tracking.IsGlobal);
        Assert.IsTrue(empty.Tracking.IsGlobal);
    }

    [TestMethod]
    public void UntrackCurrent_EachState_EndsOnlyTrackCurrent()
    {
        FzfSelection current = Over(new FzfSelectionSettings(), InputOrder);
        FzfSelection global = Over(new FzfSelectionSettings { Track = true }, InputOrder);
        current.TrackCurrent();

        current.UntrackCurrent();
        global.UntrackCurrent();

        Assert.IsTrue(current.Tracking.IsDisabled);
        Assert.IsTrue(global.Tracking.IsGlobal);
    }

    [TestMethod]
    public void ChangeMulti_ADifferentLimit_ClearsTheMarks_AndLimitsTheNextOnes()
    {
        FzfSelection selection = Over(new FzfSelectionSettings { Multi = int.MaxValue }, InputOrder);
        selection.SelectAll();

        selection.ChangeMulti(int.MaxValue);
        Assert.IsGreaterThan(1, selection.MarkedCount);

        selection.ChangeMulti(1);
        Assert.AreEqual(0, selection.MarkedCount);
        Assert.AreEqual(1, selection.Multi);

        selection.SelectAll();
        Assert.AreEqual(1, selection.MarkedCount);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => selection.ChangeMulti(-1));
    }

    [TestMethod]
    public void SelectAll_InAListOfEveryItem_MarksTheMatchesOnly()
    {
        FzfSelection selection = new(Multi);
        FzfMatchResult matches = fixture.Result("ya");
        selection.ApplyResults(fixture.Result(InputOrder, isSorted: false) with { Matches = matches });

        selection.SelectAll();

        Assert.AreEqual(1, selection.MatchedCount);
        Assert.AreEqual(1, selection.MarkedCount);
        selection.ToggleAll();
        Assert.AreEqual(0, selection.MarkedCount);
        selection.ToggleAll();
        selection.DeselectAll();
        Assert.AreEqual(0, selection.MarkedCount);
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        FzfSelection selection = new(Multi);

        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfSelection(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selection.ApplyResults(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selection.Select(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selection.Deselect(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => selection.Toggle(null!));
    }

    private static string[] Names(FzfSelection selection) => [.. selection.Marks.Select(item => item.MatchText)];

    private FzfSelection Over(FzfSelectionSettings settings, string order)
    {
        FzfSelection selection = new(settings);
        selection.ApplyResults(fixture.Result(order, isSorted: order != InputOrder));
        return selection;
    }
}
