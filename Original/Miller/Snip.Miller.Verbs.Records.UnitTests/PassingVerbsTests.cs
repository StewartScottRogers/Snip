using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary><c>decimate</c>, <c>gap</c>, <c>skip-trivial-records</c> and <c>check</c>. Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class PassingVerbsTests
{
    private const string Counted = "k=a,i=1\nk=b,i=2\nk=a,i=3\nk=b,i=4\ni=5\nk=a,i=6\n";

    [TestMethod]
    [DataRow(new[] { "-n", "2" }, "k=b,i=2\nk=b,i=4\nk=a,i=6\n", DisplayName = "last of each two")]
    [DataRow(new[] { "-n", "2", "-b" }, "k=a,i=1\nk=a,i=3\ni=5\n", DisplayName = "first of each two")]
    [DataRow(new[] { "-n", "2", "-e", "-b" }, "k=b,i=2\nk=b,i=4\nk=a,i=6\n", DisplayName = "-e wins over -b")]
    [DataRow(new[] { "-n", "2", "-g", "k" }, "k=a,i=3\nk=b,i=4\n", DisplayName = "by group, a record without the field dropped")]
    [DataRow(new string[0], "", DisplayName = "ten by default")]
    public void Run_Decimate_PassesOneOfEachBatch(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(DecimateVerb.Entry).Run(Counted, flags));

    [TestMethod]
    [DataRow(new[] { "-n", "2" }, "x=1\nx=1\n\ny=2\nx=\n\nx=1\n", DisplayName = "count")]
    [DataRow(new[] { "-n", "-2" }, "x=1\nx=1\n\ny=2\nx=\n\nx=1\n", DisplayName = "negative count")]
    [DataRow(new[] { "-g", "x" }, "x=1\nx=1\n\ny=2\nx=\n\nx=1\n", DisplayName = "a missing field is like an empty one")]
    [DataRow(new[] { "-g", "" }, "x=1\nx=1\ny=2\nx=\nx=1\n", DisplayName = "no field never changes")]
    [DataRow(new[] { "-n", "1", "-g", "x" }, "x=1\nx=1\n\ny=2\nx=\n\nx=1\n", DisplayName = "-g wins over -n")]
    public void Run_Gap_EmitsAnEmptyRecordBetweenBatches(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(GapVerb.Entry).Run("x=1\nx=1\ny=2\nx=\nx=1\n", flags));

    [TestMethod]
    public void Run_Gap_EmptyRecordHasTheContextOfTheOneAfterIt()
    {
        VerbTestRun run = new(GapVerb.Entry);

        run.Run("x=1\nx=2\n", "-n", "1");

        Assert.AreSequenceEqual(new long[] { 1, 2, 2 }, run.Contexts.Select(context => context.RecordNumber).ToArray());
    }

    [TestMethod]
    public void Run_GapOfZero_StopsAtTheSecondRecordAsMillerPanics()
    {
        Assert.AreEqual("x=1\n", new VerbTestRun(GapVerb.Entry).Run("x=1\n", "-n", "0"));
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(GapVerb.Entry).Run("x=1\nx=2\n", "-n", "0"));

        Assert.AreEqual((2, "panic: runtime error: integer divide by zero\n"), (exception.ExitCode, exception.StandardErrorText));
    }

    [TestMethod]
    public void Verbs_OnlySkipTrivialRecords_MakesTheReadersPassOverTrivialLines() =>
        Assert.AreSequenceEqual(new[] { "skip-trivial-records" }, RecordsVerbCatalogue.Verbs.Where(verb => verb.SkipsTrivialInputLines).Select(verb => verb.Name).ToArray());

    [TestMethod]
    public void Run_SkipTrivialRecords_DropsRecordsOfEmptyValues() =>
        Assert.AreEqual("a=1,b=\nc=0\n", new VerbTestRun(SkipTrivialRecordsVerb.Entry).Run("a=1,b=\na=,b=\nc=0\n"));

    [TestMethod]
    public void TransformRecord_SkipTrivialRecords_KeepsAnEmptyMapOrArrayAndDropsNoFields()
    {
        VerbTestRun run = new(SkipTrivialRecordsVerb.Entry);
        IRecordTransformer transformer = run.Parse().Construct(run.Surroundings());
        RecordListSink sink = new();
        MillerMap emptyMap = new();
        emptyMap.Put("a", MillerValue.FromMap(new MillerMap()));
        MillerMap emptyArray = new();
        emptyArray.Put("a", MillerValue.FromArray([]));

        foreach (MillerMap record in new[] { emptyMap, new MillerMap(), emptyArray })
        {
            transformer.TransformRecord(record, FirstRecord, sink);
        }

        Assert.AreSequenceEqual(new[] { emptyMap, emptyArray }, sink.Records);
    }

    [TestMethod]
    public void Run_Check_WarnsOfTheFirstEmptyNameOfEachFile()
    {
        VerbTestRun run = new(CheckVerb.Entry);

        Assert.AreEqual(string.Empty, run.Run("a=1\n=1,b=2\n=3\n"));
        Assert.AreEqual("mlr: warning: empty-string key at filename (stdin) record number 2\n", run.StandardError.ToString());
    }

    [TestMethod]
    public void TransformRecord_CheckOverTwoFiles_WarnsForEach()
    {
        VerbTestRun run = new(CheckVerb.Entry);
        IRecordTransformer transformer = run.Parse().Construct(run.Surroundings());
        MillerMap record = new();
        record.Put(string.Empty, MillerValue.Empty);

        transformer.TransformRecord(record, FirstRecord with { FileName = "x" }, new RecordListSink());
        transformer.TransformRecord(record, FirstRecord with { FileName = "y", RecordNumber = 2 }, new RecordListSink());

        Assert.AreEqual(
            "mlr: warning: empty-string key at filename x record number 1\nmlr: warning: empty-string key at filename y record number 2\n",
            run.StandardError.ToString());
    }

    private static RecordContext FirstRecord { get; } = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
}
