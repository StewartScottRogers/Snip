using Snip.Miller.Dsl.Functions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Sampling;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, with <c>--seed 1</c>.</summary>
[TestClass]
public sealed class BootstrapVerbTests
{
    private const string FiveRecords = "x=1\nx=2\nx=3\nx=4\nx=5\n";

    [TestMethod]
    [DataRow(new string[0], "x=1\nx=2\nx=2\nx=2\nx=3\n", DisplayName = "as many as came in")]
    [DataRow(new[] { "-n", "-1" }, "x=1\nx=2\nx=2\nx=2\nx=3\n", DisplayName = "-1 is the default")]
    [DataRow(new[] { "-n", "8" }, "x=1\nx=2\nx=2\nx=2\nx=3\nx=1\nx=4\nx=4\n", DisplayName = "more than came in")]
    [DataRow(new[] { "-n", "0" }, "", DisplayName = "none")]
    [DataRow(new[] { "-n", "-5" }, "", DisplayName = "a negative number")]
    public void Run_SeedOne_DrawsMlrsRecords(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(BootstrapVerb.Entry).Run(FiveRecords, flags));

    [TestMethod]
    public void Run_RecordDrawnTwice_IsEmittedAsCopiesWithItsOwnContext()
    {
        VerbTestRun run = new(BootstrapVerb.Entry);
        IRecordTransformer transformer = run.Parse("-n", "2").Construct(run.Surroundings());
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };
        MillerMap record = new();
        record.Put("x", MillerValue.FromInt(1));
        ChangingSink sink = new();

        transformer.TransformRecord(record, context, sink);
        transformer.EndOfStream(context with { RecordNumber = 9 }, sink);

        Assert.AreSequenceEqual(new[] { (1L, context), (1L, context) }, sink.Seen);
    }

    [TestMethod]
    [Timeout(120_000)]
    public void Run_Cancelled_DrawsNothing()
    {
        VerbTestRun run = new(BootstrapVerb.Entry) { Cancellation = new CancellationToken(true) };

        Assert.ThrowsExactly<OperationCanceledException>(() => run.Run(FiveRecords, "-n", "2000000000"));

        Assert.AreEqual(new MillerRandomSource(1).NextFloat64(), run.RandomSource.NextFloat64());
    }

    [TestMethod]
    public void Run_NoRecords_GivesNoneByDefaultAndPanicsWhenAskedForSome()
    {
        VerbStoppedException panic = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(BootstrapVerb.Entry).Run(string.Empty, "-n", "2"));

        Assert.AreEqual(("panic: runtime error: index out of range [0] with length 0\n", 2), (panic.StandardErrorText, panic.ExitCode));
        Assert.AreEqual(string.Empty, new VerbTestRun(BootstrapVerb.Entry).Run(string.Empty));
    }

    [TestMethod]
    [DataRow(new[] { "-n", "x" }, "mlr bootstrap: could not scan flag \"x\" argument \"x\" as int\n", 1)]
    [DataRow(new[] { "-n" }, "panic: runtime error: index out of range [3] with length 3\n", 2)]
    [DataRow(new[] { "-q" }, "mlr bootstrap: option \"-q\" not recognized\n", 1)]
    public void Parse_BadFlag_GivesMlrsMessage(string[] flags, string expected, int expectedExitCode)
    {
        VerbParseResult result = new VerbTestRun(BootstrapVerb.Entry).Parse(flags);

        Assert.AreEqual((expected, expectedExitCode), (result.StandardError, result.ExitCode));
    }

    /// <summary>Notes each record's <c>x</c> and context, then changes the record as a later verb may.</summary>
    private sealed class ChangingSink : IRecordSink
    {
        public List<(long X, RecordContext Context)> Seen { get; } = [];

        public void Emit(MillerMap record) => Assert.Fail("The record's own context is lost.");

        public void Emit(MillerMap record, RecordContext context)
        {
            this.Seen.Add((record.Get("x").IntValue, context));
            record.Put("x", MillerValue.FromInt(100));
        }
    }
}
