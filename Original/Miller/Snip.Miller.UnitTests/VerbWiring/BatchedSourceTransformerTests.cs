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

        Assert.AreEqual((1000, 1), (standardOutput.ToString().Length, output.Held.Length));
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

    /// <summary>A sequence that would count for ever ends once <c>head</c> is done, as mlr 6.24.0's does (measured).</summary>
    [TestMethod]
    [Timeout(60_000)]
    [DataRow(new[] { "head", "-n", "2" }, "i=1\ni=2\n", DisplayName = "head")]
    [DataRow(new[] { "cat", "then", "head", "-n", "2" }, "i=1\ni=2\n", DisplayName = "cat before head")]
    [DataRow(new[] { "head", "-n", "2", "then", "put", "end{print NR.FILENAME}" }, "i=1\ni=2\n1000seqgen\n", DisplayName = "NR in an end block after head")]
    [DataRow(new[] { "head", "-n", "500", "then", "put", "-q", "end{print NR}" }, "1500\n", DisplayName = "done in the second batch")]
    [DataRow(new[] { "head", "-n", "0", "then", "put", "end{print NR}" }, "1000\n", DisplayName = "head of nothing")]
    [DataRow(new[] { "put", "-q", "@c += 1; end{print @c}", "then", "head", "-n", "1" }, "2000\n", DisplayName = "quiet put before head, which never ends it")]
    public void Run_SeqgenWithoutEndAndAVerbThatIsDone_Ends(string[] verbs, string expected)
    {
        string stop = verbs[0] == "put" ? "2000" : "9000000000000000000";

        (int exitCode, string output, string error) = FakeMillerSystem.Run(["seqgen", "--stop", stop, "then", .. verbs]);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    /// <summary>One batch of 500 more is made for each verb the news has to come back through.</summary>
    [TestMethod]
    [DataRow(new[] { "put", "-q", "@c += 1; emit $*; end{print @c}", "then", "head", "-n", "1" }, "i=1\n1500\n", DisplayName = "one verb")]
    [DataRow(new[] { "put", "-q", "@c += 1; emit $*; end{print @c}", "then", "cat", "then", "head", "-n", "1" }, "i=1\n2000\n", DisplayName = "two verbs")]
    [DataRow(new[] { "put", "-q", "@c += 1; emit $*; end{print @c}", "then", "head", "-n", "1", "-g", "i", "then", "head", "-n", "1" }, "i=1\n2000\n", DisplayName = "a grouped head is a verb like any other")]
    public void Run_SeqgenWithVerbsBeforeHead_CountsABatchMoreForEach(string[] verbs, string expected)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run(["seqgen", "--stop", "1000000", "then", .. verbs]);

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    [DataRow(new[] { "tee", "out", "then", "head", "-n", "1" }, DisplayName = "tee before head")]
    [DataRow(new[] { "head", "-n", "1", "-g", "i" }, DisplayName = "grouped head")]
    public void Run_SeqgenWithNoVerbToEndIt_CountsToItsStop(string[] verbs)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run(["seqgen", "--stop", "3000", "then", .. verbs, "then", "put", "-q", "end{print NR}"]);

        Assert.AreEqual(0, exitCode);
        Assert.EndsWith("3000\n", output);
    }

    /// <summary>A failure held back for the files of <c>tee</c> ends an endless sequence at the end of its batch.</summary>
    [TestMethod]
    [Timeout(60_000)]
    public void Run_SeqgenWithoutEndAndAVerbAfterTeeFails_Ends()
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run("seqgen", "--stop", "9000000000000000000", "then", "tee", "out", "then", "put", "asserting_null($i)");

        Assert.AreEqual((1, "mlr: is_null type-assertion failed at NR=1 FNR=1 FILENAME=seqgen\n"), (exitCode, error));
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
