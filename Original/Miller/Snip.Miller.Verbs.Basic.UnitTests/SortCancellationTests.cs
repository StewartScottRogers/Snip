using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class SortCancellationTests
{
    [TestMethod]
    public void EndOfStream_Cancelled_StopsSortingAndEmitsNothing()
    {
        IRecordTransformer transformer = VerbRun.Transformer(SortVerb.Verb, "-nr", "x");
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };
        CancelledSink sink = new();
        foreach (MillerMap record in VerbRun.Read(string.Concat(Enumerable.Range(0, 20).Select(number => $"x={number}\n"))))
        {
            transformer.TransformRecord(record, context, sink);
        }

        Assert.ThrowsExactly<OperationCanceledException>(() => transformer.EndOfStream(context, sink));

        Assert.AreEqual(0, sink.Emitted);
    }

    private sealed class CancelledSink : IRecordSink
    {
        public CancellationToken Cancellation { get; } = new(true);

        public int Emitted { get; private set; }

        public void Emit(MillerMap record) => this.Emitted++;
    }
}
