using Snip.Miller.Records;

namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class BatchedSourceTransformerTests
{
    private static readonly RecordContext Context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 };

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void EndOfStream_EveryFiveHundredRecords_WritesTheHeldOutput(bool withOwnContext)
    {
        using StringWriter standardOutput = new();
        MillerOutput output = new(standardOutput, TextWriter.Null);
        BatchedSourceTransformer transformer = new(new Source(1001, withOwnContext), output);

        transformer.TransformRecord(new MillerMap(), Context, new HeldSink(output));
        transformer.EndOfStream(Context, new HeldSink(output));

        Assert.AreEqual((1000, 1), (standardOutput.ToString().Length, output.Held.ToString().Length));
    }

    /// <summary>A source that looks at the cancellation itself finds the run's, and not the one that never comes.</summary>
    [TestMethod]
    public void EndOfStream_RunIsCancelled_SourceSeesIt()
    {
        MillerOutput output = new(TextWriter.Null, TextWriter.Null);
        LookingSource source = new();

        new BatchedSourceTransformer(source, output).EndOfStream(Context, new HeldSink(output) { Cancellation = new CancellationToken(true) });

        Assert.IsTrue(source.SawCancellation);
    }

    [TestMethod]
    [DataRow(new[] { "seqgen", "--stop", "2", "then", "put", "$n=NR.FILENAME; end{print NR.FILENAME.FILENUM}", "nosuch.csv" }, "i=1,n=1seqgen\ni=2,n=2seqgen\n2seqgen1\n", DisplayName = "first: the file is never opened")]
    [DataRow(new[] { "--icsv", "cat", "then", "seqgen", "--stop", "2", "then", "put", "$n=NR.FILENAME; end{print NR.FILENAME.FILENUM}", "in.csv" }, "i=1,n=1seqgen\ni=2,n=2seqgen\n2seqgen1\n", DisplayName = "after then: the input is read and dropped")]
    public void Run_Seqgen_MakesItsOwnStream(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_SeqgenAfterThen_OpensTheFile()
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run("cat", "then", "seqgen", "--stop", "2", "nosuch.csv");

        Assert.AreEqual((1, "mlr: open nosuch.csv: The system cannot find the file specified.\n"), (exitCode, error));
    }

    private sealed class Source(int count, bool withOwnContext) : IRecordTransformer
    {
        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
            for (int index = 0; index < count; index++)
            {
                if (withOwnContext)
                {
                    sink.Emit(new MillerMap(), context);
                }
                else
                {
                    sink.Emit(new MillerMap());
                }
            }

            sink.EndStreamAs(context);
        }
    }

    private sealed class LookingSource : IRecordTransformer
    {
        public bool SawCancellation { get; private set; }

        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
        }

        public void EndOfStream(RecordContext context, IRecordSink sink) => this.SawCancellation = sink.Cancellation.IsCancellationRequested;
    }

    private sealed class HeldSink(MillerOutput output) : IRecordSink
    {
        public CancellationToken Cancellation { get; init; }

        public void Emit(MillerMap record) => output.Held.Write('x');
    }
}
