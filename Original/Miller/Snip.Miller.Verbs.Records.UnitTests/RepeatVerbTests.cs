using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Records;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0, but the one on streaming, where mlr makes every copy first.</summary>
[TestClass]
public sealed class RepeatVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-n", "2" }, "x=0x2\nx=0x2\nx=2.0\nx=2.0\nx=-1\nx=-1\nx=abc\nx=abc\ny=3\ny=3\n", DisplayName = "count")]
    [DataRow(new[] { "-n", "-1" }, "", DisplayName = "negative count")]
    [DataRow(new[] { "-f", "x" }, "x=0x2\nx=0x2\n", DisplayName = "field, ints only")]
    [DataRow(new[] { "-n", "1", "-f", "y" }, "y=3\ny=3\ny=3\n", DisplayName = "the last flag wins")]
    public void Run_Flags_RepeatsAsMiller(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(RepeatVerb.Entry).Run("x=0x2\nx=2.0\nx=-1\nx=abc\ny=3\n", flags));

    [TestMethod]
    public void TransformRecord_CountOfABillionInTheData_SendsTheFirstCopiesBeforeTheLastIsMade()
    {
        VerbTestRun run = new(RepeatVerb.Entry);
        IRecordTransformer transformer = run.Parse("-f", "x").Construct(run.Surroundings());
        MillerMap record = new();
        record.Put("x", MillerValue.InferFromText("1000000000"));
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        StoppingSink sink = new(3);

        Assert.ThrowsExactly<OperationCanceledException>(() => transformer.TransformRecord(record, context, sink));

        Assert.HasCount(3, sink.Records);
        Assert.HasCount(3, sink.Records.Distinct(ReferenceEqualityComparer.Instance));
    }

    /// <summary>A sink that ends the test's run once it has a number of records.</summary>
    private sealed class StoppingSink(int limit) : IRecordSink
    {
        public List<MillerMap> Records { get; } = [];

        public void Emit(MillerMap record)
        {
            this.Records.Add(record);
            if (this.Records.Count == limit)
            {
                throw new OperationCanceledException();
            }
        }
    }
}
