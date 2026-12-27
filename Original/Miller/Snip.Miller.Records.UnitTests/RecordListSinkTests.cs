namespace Snip.Miller.Records;

[TestClass]
public sealed class RecordListSinkTests
{
    /// <summary>A verb that emits each record twice and a count at end of stream, to drive the contract.</summary>
    private sealed class DoublingTransformer : IRecordTransformer
    {
        private long seen;

        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
            this.seen++;
            record.Put("nr", MillerValue.FromInt(context.RecordNumber));
            sink.Emit(record);
            sink.Emit(record.Copy());
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
            MillerMap count = new();
            count.Put("count", MillerValue.FromInt(this.seen));
            count.Put("file", MillerValue.FromString(context.FileName));
            sink.Emit(count);
        }
    }

    [TestMethod]
    public void Emit_FromTransformer_KeepsRecordsInOrder()
    {
        RecordListSink sink = new();
        IRecordTransformer transformer = new DoublingTransformer();
        RecordContext first = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "a.csv", FileNumber = 1 };
        RecordContext second = first with { RecordNumber = 2, FileRecordNumber = 1, FileName = "b.csv", FileNumber = 2 };

        transformer.TransformRecord(new MillerMap(), first, sink);
        transformer.TransformRecord(new MillerMap(), second, sink);
        transformer.EndOfStream(second, sink);

        Assert.HasCount(5, sink.Records);
        Assert.AreEqual("1", sink.Records[1].Get("nr").OutputText);
        Assert.AreEqual("2", sink.Records[3].Get("nr").OutputText);
        Assert.AreEqual("2", sink.Records[4].Get("count").OutputText);
        Assert.AreEqual("b.csv", sink.Records[4].Get("file").OutputText);
        Assert.AreEqual(2L, second.FileNumber);
        Assert.AreEqual(1L, second.FileRecordNumber);
    }

    [TestMethod]
    public void EmitWithContextAndEndStreamAs_SinkWithoutUseForTheContext_KeepsTheRecordOnly()
    {
        RecordListSink records = new();
        IRecordSink sink = records;
        MillerMap record = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "a.csv", FileNumber = 1 };

        sink.Emit(record, context);
        sink.EndStreamAs(context);

        Assert.AreSame(record, records.Records.Single());
    }

    [TestMethod]
    public void WantsNoMoreRecords_SinkThatCannotTell_IsFalse()
    {
        IRecordSink sink = new RecordListSink();

        Assert.IsFalse(sink.WantsNoMoreRecords);
    }

    [TestMethod]
    public void Emit_Null_Throws()
    {
        RecordListSink sink = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => sink.Emit(null!));
    }
}
