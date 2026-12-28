using System.Runtime.ExceptionServices;
using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats;
using Snip.Miller.VerbWiring;

namespace Snip.Miller;

[TestClass]
public sealed class MillerChainTests
{
    private const int LongChain = 30_000;

    private static readonly RecordContext Context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };

    /// <summary>A defect or a closed standard output is never held back behind a <c>tee</c>: it ends the run where it happens.</summary>
    [TestMethod]
    public void EndsTheRun_OnlyForTheFailuresARunReports()
    {
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerDslException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new VerbRuntimeException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerStopException("x")));
        Assert.IsTrue(MillerChain.EndsTheRun(new MillerFormatException("x")));
        Assert.IsFalse(MillerChain.EndsTheRun(new IOException("x")));
        Assert.IsFalse(MillerChain.EndsTheRun(new InvalidOperationException("x")));
    }

    [TestMethod]
    public void Send_EachRecord_TellsWhereItSitsBeforeTheFirstVerbTakesIt()
    {
        CollectingSink writer = new();
        List<(long Number, int Written)> told = [];
        MillerChain chain = new(PassOnVerbs(1), writer) { BeforeFirstVerb = context => told.Add((context.RecordNumber, writer.Values.Count)) };

        SendTwoRecordsAndEnd(chain);

        Assert.AreSequenceEqual([(1L, 0), (2L, 1)], told);
    }

    [TestMethod]
    public void Send_ThirtyThousandVerbsOnASmallStack_GivesTheWriterEachRecordInOrder()
    {
        CollectingSink writer = new();

        RunOnSmallStack(() => SendTwoRecordsAndEnd(new MillerChain(PassOnVerbs(LongChain), writer)));

        Assert.AreSequenceEqual(["1", "2"], writer.Values);
    }

    [TestMethod]
    public void End_VerbThatHoldsRecordsBeforeThirtyThousandVerbs_GivesTheWriterEachRecordInOrder()
    {
        CollectingSink writer = new();

        RunOnSmallStack(() => SendTwoRecordsAndEnd(new MillerChain([new HoldingVerb(), .. PassOnVerbs(LongChain)], writer)));

        Assert.AreSequenceEqual(["2", "1"], writer.Values);
    }

    [TestMethod]
    public void Send_FailureAtTheEndOfALongChain_ReachesTheCallerAsItIs()
    {
        MillerDslException thrown = new("x");
        MillerChain chain = new([.. PassOnVerbs(LongChain), new ActingVerb(() => throw thrown)], new CollectingSink());

        Exception caught = RunOnSmallStack(() => Assert.ThrowsExactly<MillerDslException>(() => SendTwoRecordsAndEnd(chain)));

        Assert.AreSame(thrown, caught);
    }

    [TestMethod]
    public void Send_MoreVerbsThanTheStacksHold_StopsTheRunWithExitCodeOne()
    {
        MillerChain chain = new(LargeStackVerbs(), new CollectingSink());

        MillerStopException exception = RunOnSmallStack(() => Assert.ThrowsExactly<MillerStopException>(() => SendTwoRecordsAndEnd(chain)));

        Assert.AreEqual(("mlr: the then chain is too long.\n", 1, false), (exception.StandardErrorText, exception.ExitCode, exception.EndsLaterVerbs));
    }

    /// <summary>The error is a verb's failure like any other, so a <c>tee</c> before it still gets the rest of the batch (ADR-0255).</summary>
    [TestMethod]
    public void Send_MoreVerbsThanTheStacksHoldAfterTee_GivesTheTeeEveryRecordFirst()
    {
        int seen = 0;
        MillerChain chain = new([new OutputVerbTransformer(new ActingVerb(() => seen++)), .. LargeStackVerbs()], new CollectingSink());

        RunOnSmallStack(() => Assert.ThrowsExactly<MillerStopException>(() => SendTwoRecordsAndEnd(chain)));

        Assert.AreEqual(2, seen);
    }

    private static int SendTwoRecordsAndEnd(MillerChain chain)
    {
        chain.Send(RecordOf("1"), Context);
        chain.Send(RecordOf("2"), Context with { RecordNumber = 2, FileRecordNumber = 2 });
        chain.End(Context);
        return 0;
    }

    private static MillerMap RecordOf(string value)
    {
        MillerMap record = new();
        record.Put("a", MillerValue.FromString(value));
        return record;
    }

    private static IRecordTransformer[] PassOnVerbs(int count) => [.. Enumerable.Repeat(new ActingVerb(() => { }), count)];

    /// <summary>More stack than ADR-0254's two fresh stacks of 16 MB have, in few verbs.</summary>
    private static IRecordTransformer[] LargeStackVerbs() => [.. Enumerable.Repeat(new LargeStackVerb(), 1_000)];

    /// <summary>Runs code on a thread with a 256 KB stack, half of what macOS gives a secondary thread.</summary>
    private static T RunOnSmallStack<T>(Func<T> action)
    {
        T result = default!;
        ExceptionDispatchInfo? failure = null;
        Thread thread = new(
            () =>
            {
                try
                {
                    result = action();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            256 * 1024);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return result;
    }

    private sealed class ActingVerb(Action act) : IRecordTransformer
    {
        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
            act();
            sink.Emit(record);
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
        }
    }

    private sealed class LargeStackVerb : IRecordTransformer
    {
        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
            Span<byte> used = stackalloc byte[48 * 1024];
            used[(int)context.RecordNumber] = 1;
            sink.Emit(record);
            used.Clear();
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
        }
    }

    /// <summary>Holds its records to the end, then emits them last first, as <c>tac</c> does.</summary>
    private sealed class HoldingVerb : IRecordTransformer
    {
        private readonly Stack<MillerMap> held = new();

        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => this.held.Push(record);

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
            while (this.held.TryPop(out MillerMap? record))
            {
                sink.Emit(record);
            }
        }
    }

    private sealed class CollectingSink : IRecordSink
    {
        public List<string> Values { get; } = [];

        public void Emit(MillerMap record) => this.Values.Add(record.Get("a").OutputText);
    }
}
