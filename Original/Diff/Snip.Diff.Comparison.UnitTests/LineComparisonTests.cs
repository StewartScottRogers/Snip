using System.Text;

namespace Snip.Diff.Comparison;

[TestClass]
public sealed class LineComparisonTests
{
    // Each answer is what the pinned GNU diff 3.12 prints (ADR-0590), one line per letter.
    [TestMethod]
    [DataRow("a b c", "a b b c", "2a3")]
    [DataRow("a b b c", "a b c", "3d2")]
    [DataRow("x x x", "x x", "3d2")]
    [DataRow("p . q", "p . n . q", "2a3,4")]
    [DataRow("a b a", "a b a b a", "3a4,5")]
    [DataRow("q a a", "Z a a a", "1c1,2")]
    [DataRow("a a q", "a a a Z", "3c3,4")]
    [DataRow("a a a q", "a a", "3,4d2")]
    [DataRow("a b b b c", "a Z b b c", "2c2")]
    [DataRow("a b", "b a", "1d0 2a2")]
    [DataRow("a b c a b b a", "c b a b a c", "1,2d0 4d1 5a3 7a6")]
    [DataRow("b a a b", "a b c b", "1,2d0 3a2,3")]
    [DataRow("a b c", "a b c", "")]
    [DataRow("", "a b", "0a1,2")]
    [DataRow("a b", "", "1,2d0")]
    [DataRow("a b", "c d", "1,2c1,2")]
    public void Compare_GivesDiffsRuns(string old, string @new, string expected) =>
        Assert.AreEqual(expected, Describe(Lines(old), Lines(@new), horizon: 0));

    // Under -d no line is left out of the search, so another of two equal lines is kept than without it.
    [TestMethod]
    [DataRow(false, "1c1 3,4d2")]
    [DataRow(true, "1,2c1 4d2")]
    public void Compare_Minimal_SearchesTheLinesTheOtherFileLacksToo(bool minimal, string expected) => Assert.AreEqual(
        expected,
        Describe(LineComparison.Compare(Lines("b a a c"), Lines("d a"), 0, new LineKey(LineIgnore.None, utf8: true), CancellationToken.None, minimal)));

    [TestMethod]
    [DataRow(0, "1,2d0 3a2,3")]
    [DataRow(3, "1,2d0 4a3,4")]
    public void Compare_ShowsARunAsFarIntoTheCommonEndAsTheHorizonAllows(int horizon, string expected) =>
        Assert.AreEqual(expected, Describe(Lines("b a a b"), Lines("a b c b"), horizon));

    [TestMethod]
    public void Compare_ALastLineWithoutANewlineIsNotTheSameLine() =>
        Assert.AreEqual("2c2", Describe(LineSet.Split("a\nb"u8.ToArray()), LineSet.Split("a\nb\n"u8.ToArray()), horizon: 0));

    [TestMethod]
    public void Compare_PastTheCostLimit_StillTurnsTheOldIntoTheNew()
    {
        Random random = new(7);
        for (int round = 0; round < 200; round++)
        {
            int[] old = [.. Enumerable.Range(0, random.Next(60)).Select(_ => random.Next(4))];
            int[] @new = [.. Enumerable.Range(0, random.Next(60)).Select(_ => random.Next(4))];

            IReadOnlyList<ChangedRun> runs = LineComparison.Compare(old, @new, 4, costLimit: 1 + (round % 5), CancellationToken.None);

            CollectionAssert.AreEqual(@new, Apply(old, @new, runs), $"round {round}");
        }
    }

    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void Compare_LargeAndVeryDifferentFiles_Ends()
    {
        Random random = new(1);
        int[] old = [.. Enumerable.Range(0, 100_000).Select(_ => random.Next(20))];
        int[] @new = [.. Enumerable.Range(0, 100_000).Select(_ => random.Next(20))];

        IReadOnlyList<ChangedRun> runs = LineComparison.Compare(old, @new, 20, LineComparison.CostLimit(200_000), CancellationToken.None);

        CollectionAssert.AreEqual(@new, Apply(old, @new, runs));
    }

    // A block of one file rewritten around blank lines: the blank lines do not tie the change together.
    [TestMethod]
    public void Compare_ARewrittenBlockWithRepeatedLines_IsOneRun()
    {
        LineSet old = Lines("a b c d . e f g h");
        LineSet @new = Lines("p . q . r . s . t . u . v");

        Assert.AreEqual("1,9c1,13", Describe(old, @new, horizon: 0));
    }

    [TestMethod]
    public void Compare_Cancelled_Stops() =>
        Assert.ThrowsExactly<OperationCanceledException>(() => LineComparison.Compare(Lines("a b"), Lines("b a"), 0, new CancellationToken(canceled: true)));

    // Under -d no cost limit ends the search, which for these files goes on for minutes.
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Compare_Minimal_CancelledWhileSearching_Stops()
    {
        Random random = new(1);
        LineSet old = Lines(string.Join(' ', Enumerable.Range(0, 100_000).Select(_ => random.Next(20))));
        LineSet @new = Lines(string.Join(' ', Enumerable.Range(0, 100_000).Select(_ => random.Next(20))));
        using CancellationTokenSource cancelled = new(TimeSpan.FromMilliseconds(500));

        Assert.ThrowsExactly<OperationCanceledException>(() =>
            LineComparison.Compare(old, @new, 0, new LineKey(LineIgnore.None, utf8: true), cancelled.Token, minimal: true));
    }

    [TestMethod]
    [DataRow(10, 4096)]
    [DataRow(4_000_000, 8000)]
    public void CostLimit_GrowsWithVeryLargeFiles(int lines, int expected) => Assert.AreEqual(expected, LineComparison.CostLimit(lines));

    private static LineSet Lines(string letters) =>
        LineSet.Split(Encoding.ASCII.GetBytes(string.Concat(letters.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(letter => letter + "\n"))));

    private static int[] Apply(int[] old, int[] @new, IReadOnlyList<ChangedRun> runs)
    {
        List<int> result = [];
        int kept = 0;
        foreach (ChangedRun run in runs)
        {
            result.AddRange(old[kept..run.OldStart]);
            result.AddRange(@new[run.NewStart..run.NewEnd]);
            kept = run.OldEnd;
        }

        result.AddRange(old[kept..]);
        return [.. result];
    }

    private static string Describe(LineSet old, LineSet @new, int horizon) =>
        Describe(LineComparison.Compare(old, @new, horizon, CancellationToken.None));

    private static string Describe(IReadOnlyList<ChangedRun> runs) => string.Join(' ', runs
        .Select(run => run.OldCount == 0 ? $"{run.OldStart}a{Range(run.NewStart, run.NewCount)}"
            : run.NewCount == 0 ? $"{Range(run.OldStart, run.OldCount)}d{run.NewStart}"
            : $"{Range(run.OldStart, run.OldCount)}c{Range(run.NewStart, run.NewCount)}"));

    private static string Range(int start, int count) => count > 1 ? $"{start + 1},{start + count}" : $"{start + 1}";
}
