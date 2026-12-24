using System.Diagnostics;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Sampling;

/// <summary>Every expected output is measured from the pinned mlr 6.24.0, with <c>--seed 1</c>.</summary>
[TestClass]
public sealed class ShuffleVerbTests
{
    [TestMethod]
    public void Run_SeedOne_GivesMlrsOrderAndLeavesTheNextDrawToTheNextVerb()
    {
        VerbTestRun run = new(ShuffleVerb.Entry);

        string output = run.Run("x=1\nx=2\nx=3\nx=4\nx=5\n");

        Assert.AreEqual("x=1\nx=5\nx=3\nx=2\nx=4\n", output);
        Assert.AreSequenceEqual(new long[] { 1, 5, 3, 2, 4 }, run.Contexts.Select(context => context.RecordNumber));
        Assert.AreEqual(0.6868230728671094, run.RandomSource.NextFloat64());
    }

    [TestMethod]
    public void Run_SeedNotFixed_EmitsEachRecordOnce()
    {
        long seed = Stopwatch.GetTimestamp();
        string[] lines = [.. Enumerable.Range(1, 1000).Select(number => $"x={number}")];

        string[] output = new VerbTestRun(ShuffleVerb.Entry) { RandomSource = new MillerRandomSource(seed) }
            .Run(string.Join('\n', lines)).Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.AreSequenceEqual(lines.Order(StringComparer.Ordinal), output.Order(StringComparer.Ordinal), $"seed {seed}");
    }

    [TestMethod]
    public void Run_Cancelled_DrawsNothing()
    {
        VerbTestRun run = new(ShuffleVerb.Entry) { Cancellation = new CancellationToken(true) };

        Assert.ThrowsExactly<OperationCanceledException>(() => run.Run("x=1\nx=2\n"));

        Assert.AreEqual(new MillerRandomSource(1).NextFloat64(), run.RandomSource.NextFloat64());
    }

    [TestMethod]
    public void Run_NoRecords_EmitsNone() => Assert.AreEqual(string.Empty, new VerbTestRun(ShuffleVerb.Entry).Run(string.Empty));

    [TestMethod]
    public void Parse_AnyFlag_IsRefused()
    {
        VerbParseResult result = new VerbTestRun(ShuffleVerb.Entry).Parse("-n", "3");

        Assert.AreEqual(("mlr shuffle: option \"-n\" not recognized\n", 1), (result.StandardError, result.ExitCode));
    }
}
