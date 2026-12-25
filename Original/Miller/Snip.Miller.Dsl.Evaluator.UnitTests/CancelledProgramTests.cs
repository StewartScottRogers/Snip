using Snip.Miller.Dsl.Evaluator.Verbs;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>Programs that never end, or not for hours, and stop when the run is cancelled (ADR-0381). mlr has nothing to compare with.</summary>
[TestClass]
public sealed class CancelledProgramTests
{
    [TestMethod]
    [Timeout(120_000)]
    [DataRow("end{while(true){}}")]
    [DataRow("begin{while(true){}}")]
    [DataRow("while(true){}")]
    [DataRow("end{do{}while(true)}")]
    [DataRow("end{for(;;){}}")]
    [DataRow("end{for(int i = 0; true; i += 1){@x[1] = i}}")]
    [DataRow("end{while(true){while(true){if(true){break}}}}")]
    [DataRow("end{while(true){for(k,v in {\"a\":1}){}}}")]
    [DataRow("end{while(true){for((k1,k2),v in {\"a\":{\"b\":1}}){}}}")]
    [DataRow("end{while(true){for(e in [1,2]){}}}")]
    [DataRow("func f(n) {return n < 2 ? n : f(n-1) + f(n-2)} end{print f(200)}")]
    [DataRow("subr s(n) {if(n > 0) {call s(n-1); call s(n-1)}} end{call s(200)}")]
    [DataRow("end{while(true){@y = sort([5,2,3,1,4], func(a,b) {return b <=> a})}}")]
    [DataRow("end{while(true){@y = apply([1,2], func(e) {return e ** 2})}}")]
    public void Run_ProgramWithoutEnd_StopsWhenCancelled(string program)
    {
        using CancellationTokenSource cancelling = new();
        CancellingSink sink = new(cancelling);
        IRecordTransformer transformer = DslVerbs.All.Single(verb => verb.Name == "put").Parse(["put", "-q", program], 0, new DslTestEnvironment().Environment).Transformer!;
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 };

        Assert.ThrowsExactly<OperationCanceledException>(() =>
        {
            transformer.TransformRecord(new MillerMap(), context, sink);
            transformer.EndOfStream(context, sink);
        });

        Assert.AreEqual(CancellingSink.LooksBeforeCancelling, sink.Looks);
    }

    /// <summary>Is cancelled while the program runs: once it has looked at the cancellation often enough to be well inside its loop.</summary>
    private sealed class CancellingSink(CancellationTokenSource cancelling) : IRecordSink
    {
        public const int LooksBeforeCancelling = 1000;

        public int Looks { get; private set; }

        public CancellationToken Cancellation
        {
            get
            {
                if (++this.Looks == LooksBeforeCancelling)
                {
                    cancelling.Cancel();
                }

                return cancelling.Token;
            }
        }

        public void Emit(MillerMap record) => Assert.Fail("put -q passes no record on.");
    }
}
