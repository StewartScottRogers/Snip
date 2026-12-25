using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats;

/// <summary>What the verbs do at the end of the stream, or on a record, once the run is cancelled: the sink does not look at it here, so only the verb can.</summary>
[TestClass]
public sealed class CancelledRunTests
{
    private const string Fixture = "x=3,y=1\nx=1,y=0\nx=2,y=1\nx=5,y=0\n";

    [TestMethod]
    [DataRow("stats1 -a p50 -f x")]
    [DataRow("stats1 -a median -f x -s")]
    [DataRow("stats1 -a p10,p90 -f x -w 3")]
    [DataRow("stats2 -a logireg -f x,y")]
    [DataRow("stats2 -a logireg --fit -f x,y")]
    public void Run_Cancelled_StopsBeforeItsLongWork(string arguments)
    {
        List<string> argv = ["mlr", .. arguments.Split(' ')];
        IRecordTransformer transformer = StatsVerbCatalogue.Registrations.Single(entry => entry.Name == argv[1]).ParseFlags(argv, 1).Transformer!;
        CancelledSink sink = new();

        Assert.ThrowsExactly<OperationCanceledException>(() => StatsVerbRunner.Feed(transformer, Fixture, sink));
    }

    private sealed class CancelledSink : IRecordSink
    {
        public CancellationToken Cancellation { get; } = new(true);

        public void Emit(MillerMap record)
        {
        }
    }
}
