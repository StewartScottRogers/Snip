namespace Snip.Fd.Exec;

[TestClass]
public sealed class BatchCommandLineLimitTests
{
    private static readonly FdPlaceholderExpander Expander = new(FdPathSyntax.Unix, null);

    [TestMethod]
    public void Constructor_LimitBelowOne_Throws()
    {
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new BatchCommandLineLimit(0));
    }

    [TestMethod]
    public void ForPlatform_Windows_IsFdsMeasuredLimit()
    {
        Assert.AreEqual(8191, BatchCommandLineLimit.ForPlatform(isWindows: true).Limit);
    }

    [TestMethod]
    public void ForPlatform_NotWindows_IsTheUnixLimit()
    {
        Assert.AreEqual(BatchCommandLineLimit.UnixLimit, BatchCommandLineLimit.ForPlatform(isWindows: false).Limit);
    }

    [TestMethod]
    public void CostOf_Arguments_IsEachArgumentsUtf8BytesPlusNine()
    {
        // "é" is two UTF-8 bytes.
        int cost = BatchCommandLineLimit.CostOf(["ab", "é"]);

        Assert.AreEqual(2 + 9 + 2 + 9, cost);
    }

    [TestMethod]
    public void SplitIntoBatches_MeasuredFdSplit_KeepsEachRunWithinTheLimit()
    {
        // Measured on fd 10.5.2 under Windows: "../j.exe -n $ARGS.positional|length --args" with paths
        // "./1000.txt" onwards runs 427 paths in the first batch (75 + 427 * 19 = 8188, one more is 8207).
        FdCommandTemplate command = FdCommandTemplate.ForBatch(["../j.exe", "-n", "$ARGS.positional|length", "--args"]);
        string[] paths = [.. Enumerable.Range(1000, 1000).Select(index => $"./{index}.txt")];

        List<IReadOnlyList<string>> batches = [.. BatchCommandLineLimit.ForPlatform(isWindows: true).SplitIntoBatches([command], paths, 0, Expander)];

        Assert.HasCount(427, batches[0]);
        Assert.AreEqual(1000, batches.Sum(batch => batch.Count));
        CollectionAssert.AreEqual(paths, batches.SelectMany(batch => batch).ToArray());
    }

    [TestMethod]
    public void SplitIntoBatches_TwoPathsFillTheLimitExactly_TheThirdStartsANewBatch()
    {
        // "p" costs 10 and each "./x" costs 12: 10 + 12 + 12 = 34.
        FdCommandTemplate command = FdCommandTemplate.ForBatch(["p"]);

        List<IReadOnlyList<string>> batches = [.. new BatchCommandLineLimit(34).SplitIntoBatches([command], ["./x", "./y", "./z"], 0, Expander)];

        Assert.HasCount(2, batches);
        CollectionAssert.AreEqual(new[] { "./x", "./y" }, batches[0].ToArray());
        CollectionAssert.AreEqual(new[] { "./z" }, batches[1].ToArray());
    }

    [TestMethod]
    public void SplitIntoBatches_BatchSizeReachedFirst_SplitsByCount()
    {
        FdCommandTemplate command = FdCommandTemplate.ForBatch(["p"]);

        List<IReadOnlyList<string>> batches = [.. new BatchCommandLineLimit(1000).SplitIntoBatches([command], ["./x", "./y", "./z"], 2, Expander)];

        Assert.HasCount(2, batches);
        Assert.HasCount(2, batches[0]);
    }

    [TestMethod]
    public void SplitIntoBatches_PathAlonePastTheLimit_GetsABatchOfItsOwn()
    {
        FdCommandTemplate command = FdCommandTemplate.ForBatch(["p"]);

        List<IReadOnlyList<string>> batches = [.. new BatchCommandLineLimit(15).SplitIntoBatches([command], ["./long-path", "./another"], 0, Expander)];

        Assert.HasCount(2, batches);
        CollectionAssert.AreEqual(new[] { "./long-path" }, batches[0].ToArray());
    }

    [TestMethod]
    public void SplitIntoBatches_SeveralCommands_EveryCommandStaysWithinTheLimit()
    {
        // "p" (10) fits all three paths (12 each) in 47; "longer-program" (23) fits only two.
        FdCommandTemplate shortCommand = FdCommandTemplate.ForBatch(["p"]);
        FdCommandTemplate longCommand = FdCommandTemplate.ForBatch(["longer-program"]);

        List<IReadOnlyList<string>> batches = [.. new BatchCommandLineLimit(47).SplitIntoBatches([shortCommand, longCommand], ["./x", "./y", "./z"], 0, Expander)];

        Assert.HasCount(2, batches);
        Assert.HasCount(2, batches[0]);
        Assert.HasCount(1, batches[1]);
    }

    [TestMethod]
    public void SplitIntoBatches_NoPaths_NoBatches()
    {
        FdCommandTemplate command = FdCommandTemplate.ForBatch(["p"]);

        List<IReadOnlyList<string>> batches = [.. new BatchCommandLineLimit(100).SplitIntoBatches([command], [], 0, Expander)];

        Assert.IsEmpty(batches);
    }

    [TestMethod]
    public void SplitIntoBatches_NegativeBatchSize_Throws()
    {
        _ = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => new BatchCommandLineLimit(100).SplitIntoBatches([FdCommandTemplate.ForBatch(["p"])], [], -1, Expander));
    }
}
