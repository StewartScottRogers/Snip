namespace Snip.Mcp;

/// <summary>The shares of the calls in progress never add up to more than the budget (ADR-0353).</summary>
[TestClass]
public sealed class CallMemoryBudgetTests
{
    private const long Megabyte = 1024 * 1024;

    [TestMethod]
    [DataRow(64_000L, 2048L, DisplayName = "much gives a call the most")]
    [DataRow(2048L, 544L, DisplayName = "2 GB")]
    [DataRow(512L, 128L, DisplayName = "512 MB")]
    [DataRow(50L, null, DisplayName = "too little")]
    [DataRow(0L, null, DisplayName = "nothing")]
    public void TryTake_FirstCall_GetsTheMinimumAndHalfOfTheRestUpToTheMaximum(long freeMegabytes, long? expectedMegabytes)
    {
        using CallMemoryShare? share = new CallMemoryBudget(() => freeMegabytes * Megabyte, calls: 16).TryTake();

        Assert.AreEqual(expectedMegabytes * Megabyte, share?.Bytes);
    }

    [TestMethod]
    [DataRow(400L, 4)]
    [DataRow(1366L, 16, DisplayName = "from here every call the server runs gets a share")]
    [DataRow(16_000L, 16)]
    [DataRow(130_000L, 16)]
    public void TryTake_AsManyCallsAsTheServerRuns_NeverPassThreeQuartersTogether(long freeMegabytes, int expectedShares)
    {
        CallMemoryBudget budget = new(() => freeMegabytes * Megabyte, calls: 16);

        CallMemoryShare[] shares = [.. Enumerable.Range(0, 16).Select(_ => budget.TryTake()).OfType<CallMemoryShare>()];

        Assert.HasCount(expectedShares, shares);
        Assert.IsLessThanOrEqualTo(freeMegabytes * Megabyte * 3 / 4, shares.Sum(share => share.Bytes));
        Assert.IsTrue(shares.All(share => share.Bytes is >= CallMemoryBudget.MinimumShare and <= CallMemoryBudget.MaximumShare));
    }

    [TestMethod]
    public void TryTake_TooLittleIsLeft_GivesNothingUntilAShareIsDisposed()
    {
        CallMemoryBudget budget = new(() => 100 * Megabyte, calls: 1);

        CallMemoryShare first = budget.TryTake()!;
        CallMemoryShare? refused = budget.TryTake();
        first.Dispose();
        first.Dispose();
        CallMemoryShare? next = budget.TryTake();
        CallMemoryShare? nextRefused = budget.TryTake();

        Assert.IsNull(refused);
        Assert.AreEqual(first.Bytes, next?.Bytes);
        Assert.IsNull(nextRefused);
    }

    // What the calls in progress hold is no longer free: measured then, it would be counted twice.
    [TestMethod]
    public void TryTake_FreeMemoryChanges_CountsOnceNoCallIsInProgress()
    {
        long free = 2048 * Megabyte;
        CallMemoryBudget budget = new(() => free, calls: 16);

        CallMemoryShare first = budget.TryTake()!;
        free = 512 * Megabyte;
        CallMemoryShare second = budget.TryTake()!;
        first.Dispose();
        CallMemoryShare third = budget.TryTake()!;
        second.Dispose();
        third.Dispose();
        CallMemoryShare afterAll = budget.TryTake()!;

        Assert.AreEqual(544 * Megabyte, first.Bytes);
        Assert.AreEqual(288 * Megabyte, second.Bytes);
        Assert.AreEqual(416 * Megabyte, third.Bytes);
        Assert.AreEqual(128 * Megabyte, afterAll.Bytes);
    }
}
