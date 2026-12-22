namespace Snip.Fzf.Render.Sections;

/// <summary>
/// <see cref="FzfInfoView.CounterText"/>. The counts, marks, sort and tracking signs and the failed command were measured
/// on 2026-12-21 on the pinned fzf 0.76.0's screen; the blocked, waiting and progress signs, which last too short a time
/// to capture, follow <c>printInfoImpl</c> in <c>src/terminal.go</c>.
/// </summary>
[TestClass]
public sealed class FzfInfoViewTests
{
    [TestMethod]
    public void CounterText_FoundAndCount_ShowsBoth() => Assert.AreEqual("3/10", new FzfInfoView(3, 10).CounterText);

    [TestMethod]
    public void CounterText_MoreFoundThanCounted_ShowsFoundTwice() => Assert.AreEqual("3/3", new FzfInfoView(3, 2).CounterText);

    [TestMethod]
    [DataRow(0, "3/10")]
    [DataRow(5, "3/10 (2/5)")]
    [DataRow(int.MaxValue, "3/10 (2)")]
    public void CounterText_MultiLimit_ShowsTheMarks(int limit, string expected) =>
        Assert.AreEqual(expected, new FzfInfoView(3, 10) { MultiLimit = limit, SelectedCount = 2 }.CounterText);

    [TestMethod]
    [DataRow(FzfSortIndicator.Sorted, "3/10 +S")]
    [DataRow(FzfSortIndicator.Unsorted, "3/10 -S")]
    public void CounterText_ToggledSort_ShowsItsSign(FzfSortIndicator sort, string expected) =>
        Assert.AreEqual(expected, new FzfInfoView(3, 10) { Sort = sort }.CounterText);

    [TestMethod]
    [DataRow(FzfTrackIndicator.Global, false, "3/10 +T")]
    [DataRow(FzfTrackIndicator.Global, true, "3/10 +T*")]
    [DataRow(FzfTrackIndicator.Current, false, "3/10 +t")]
    [DataRow(FzfTrackIndicator.Current, true, "3/10 +t*")]
    public void CounterText_Tracking_ShowsItsSign(FzfTrackIndicator track, bool blocked, string expected) =>
        Assert.AreEqual(expected, new FzfInfoView(3, 10) { Track = track, IsTrackBlocked = blocked }.CounterText);

    [TestMethod]
    [DataRow(0, "3/10")]
    [DataRow(42, "3/10 (42%)")]
    [DataRow(100, "3/10")]
    public void CounterText_Progress_ShowsWhileUnderWay(int percent, string expected) =>
        Assert.AreEqual(expected, new FzfInfoView(3, 10) { ProgressPercent = percent }.CounterText);

    [TestMethod]
    public void CounterText_EverySign_KeepsFzfsOrder()
    {
        FzfInfoView view = new(3, 10)
        {
            MultiLimit = int.MaxValue,
            Sort = FzfSortIndicator.Sorted,
            Track = FzfTrackIndicator.Global,
            IsWaiting = true,
            ProgressPercent = 7,
        };

        Assert.AreEqual("3/10 (0) +S +T (..) (7%)", view.CounterText);
    }

    [TestMethod]
    [DataRow(0, "[Command failed: exit 3]")]
    [DataRow(4, "0/4")]
    public void CounterText_FailedCommand_ShowsWhileThereAreNoItems(int count, string expected) =>
        Assert.AreEqual(expected, new FzfInfoView(0, count) { FailedCommand = "exit 3" }.CounterText);
}
