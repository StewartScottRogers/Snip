using System.Text;
using Snip.Fzf.Actions.Movement;
using Snip.Fzf.Filter;
using Snip.Fzf.Session.Items;
using Snip.Fzf.Session.Matching;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Display;

/// <summary>
/// <c>toggle-raw</c>, <c>enable-raw</c> and <c>disable-raw</c>. Measured with fzf 0.76.0 under <c>script</c> in WSL on
/// 2026-12-21 over <c>xa b c d xe f xg</c> with <c>-m --no-sort</c>: after each action <c>execute-silent</c> logged
/// <c>${FZF_RAW:-off}:$FZF_POS:$FZF_SELECT_COUNT:$FZF_CURRENT_ITEM</c>.
/// </summary>
[TestClass]
public sealed class FzfRawModeActionTests
{
    private static readonly string[] Letters = ["xa", "b", "c", "d", "xe", "f", "xg"];

    [TestMethod]
    [DataRow("x", 1, 5, "xe", DisplayName = "the item stays under the cursor when every item is listed")]
    [DataRow("zz", 0, 1, "xa", DisplayName = "an empty list starts at the first item")]
    public async Task EnableRaw_ListsEveryItem(string query, int cursor, int position, string current)
    {
        RawList list = new(Letters, query, isRaw: false, cursor);

        await list.Harness.RunAsync("enable-raw");

        Assert.IsTrue(list.Harness.Display.IsRaw);
        Assert.AreEqual(7, list.Selection.Results.Count);
        Assert.AreEqual((position, current), list.Shown);
    }

    [TestMethod]
    [DataRow("x", 3, 2, "xe", DisplayName = "d: xe is one away")]
    [DataRow("x", 2, 2, "xe", DisplayName = "c: xa and xe are both two away, and the later wins")]
    [DataRow("x", 5, 3, "xg", DisplayName = "f: xe and xg are both one away, and the later wins")]
    [DataRow("x", 4, 2, "xe", DisplayName = "xe matches and stays")]
    [DataRow("e", 1, 1, "xe", DisplayName = "one match")]
    [DataRow("zz", 2, 1, "", DisplayName = "no match")]
    public async Task DisableRaw_MovesToTheNearestMatch(string query, int cursor, int position, string current)
    {
        RawList list = new(Letters, query, isRaw: true, cursor);

        await list.Harness.RunAsync("disable-raw");

        Assert.IsFalse(list.Harness.Display.IsRaw);
        Assert.AreEqual((position, current), list.Shown);
    }

    [TestMethod]
    public async Task DisableRaw_UnmarksWhatDoesNotMatch()
    {
        RawList list = new(Letters, "x", isRaw: true, cursor: 1);
        list.Mark("xa");
        list.Mark("b");

        await list.Harness.RunAsync("disable-raw");

        Assert.AreEqual("xa", string.Join('|', list.Selection.Marks.Select(item => item.OriginalText)));
        Assert.AreEqual((1, "xa"), list.Shown);
    }

    [TestMethod]
    [DataRow("enable-raw", true)]
    [DataRow("disable-raw", false)]
    public async Task RawAction_AlreadyInThatMode_LeavesTheListAlone(string action, bool isRaw)
    {
        RawList list = new(Letters, "x", isRaw, cursor: 1);
        FzfMatchResult before = list.Selection.Results;

        await list.Harness.RunAsync(action);

        Assert.AreSame(before, list.Selection.Results);
        Assert.AreEqual(isRaw, list.Harness.Display.IsRaw);
    }

    [TestMethod]
    public async Task ToggleRaw_TurnsRawModeOnAndOff()
    {
        RawList list = new(Letters, "x", isRaw: false, cursor: 0);

        await list.Harness.RunAsync("toggle-raw");
        int listedRaw = list.Selection.Results.Count;
        await list.Harness.RunAsync("toggle-raw");

        Assert.AreEqual(7, listedRaw);
        Assert.AreEqual(3, list.Selection.Results.Count);
    }

    /// <summary>Measured: <c>seq 40</c> with <c>-q 3</c>, Up three times to <c>30</c> on the fourth row, then <c>toggle-raw</c>: the first jump label accepts <c>27</c>.</summary>
    [TestMethod]
    public async Task ToggleRaw_KeepsTheScreenRow()
    {
        RawList list = new([.. Enumerable.Range(1, 40).Select(number => $"{number}")], "3", isRaw: false, cursor: 3);

        await list.Harness.RunAsync("toggle-raw");

        Assert.AreEqual((30, "30"), list.Shown);
        Assert.AreEqual("27", list.Selection.Results.Items[list.Viewport.Offset].Item.OriginalText);
    }

    /// <summary>Near the start of the list the row cannot be kept: the offset stops at the first entry.</summary>
    [TestMethod]
    public async Task ToggleRaw_NearTheStart_StopsTheOffsetAtTheFirstEntry()
    {
        RawList list = new(Letters, "x", isRaw: true, cursor: 4);

        await list.Harness.RunAsync("toggle-raw");

        Assert.AreEqual(0, list.Viewport.Offset);
    }

    [TestMethod]
    [DataRow("enable-raw", false)]
    [DataRow("disable-raw", true)]
    public async Task RawAction_NothingRead_KeepsTheCursorAtTheStart(string action, bool isRaw)
    {
        RawList list = new([], "x", isRaw, cursor: 0);

        await list.Harness.RunAsync(action);

        Assert.AreEqual((1, string.Empty), list.Shown);
    }

    private sealed class RawList
    {
        private readonly FzfSessionItem[] items;

        public RawList(string[] lines, string query, bool isRaw, int cursor)
        {
            items = [.. lines.Select((line, index) => FzfSessionItem.Create(index, Encoding.UTF8.GetBytes(line), new FzfFilterSettings()))];
            Harness.Display.IsRaw = isRaw;
            Harness.Display.AllItems = List(items);
            Harness.Display.Matches = List(items.Where(item => item.OriginalText.Contains(query, StringComparison.Ordinal)));
            Selection.ApplyResults(isRaw ? Harness.Display.AllItems : Harness.Display.Matches);
            Selection.SetCursor(cursor);
            Harness.Context.Provide(Selection);
            Harness.Context.Provide<IFzfListViewport>(Viewport);
        }

        public DisplayHarness Harness { get; } = new();

        public FzfSelection Selection { get; } = new(new FzfSelectionSettings { Multi = int.MaxValue });

        public FakeListViewport Viewport { get; } = new(maxItems: 8);

        /// <summary>Gets the cursor's position from 1 and the item under it, empty when nothing is listed.</summary>
        public (int Position, string Current) Shown => (Selection.Cursor + 1, Selection.Current?.Item.OriginalText ?? string.Empty);

        public void Mark(string line) => Assert.IsTrue(Selection.Select(items.Single(item => item.OriginalText == line)));

        private FzfMatchResult List(IEnumerable<FzfSessionItem> listed) =>
            new([.. listed.Select(FzfMatchedItem.Unranked)], string.Empty, items.Length, false, true, default, 0);
    }
}
