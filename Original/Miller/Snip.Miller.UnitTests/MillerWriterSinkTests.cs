using Snip.Miller.Dsl.Functions;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

[TestClass]
public sealed class MillerWriterSinkTests
{
    /// <summary>The chain gives every record its context; a caller that has none gets the place mlr names before it reads anything.</summary>
    [TestMethod]
    public void Emit_ErrorInARecordWithoutAContext_NamesThePlaceBeforeTheInput()
    {
        using StringWriter output = new();
        MillerOptions options = new();
        options.Writer.FailOnDataError = true;
        MillerCollectionText collectionText = new(MillerFunctionRegistrars.CreateRegistry(), new MillerFunctionContext(TimeProvider.System, new FakeMillerSystem(), new FakeMillerSystem(), new FakeMillerFiles()));
        MillerWriterSink sink = new(new NamesWriter(), options, new MillerOutput(output, output), collectionText);
        MillerMap good = new();
        good.Put("a", MillerValue.FromInt(1));
        MillerMap bad = new();
        bad.Put("c", MillerValue.Error);

        sink.Emit(good);
        MillerStopException exception = Assert.ThrowsExactly<MillerStopException>(() => sink.Emit(bad));

        Assert.IsTrue(exception.IsDataError);
        Assert.AreEqual("mlr: data error at NR=0 FNR=0 FILENAME=(stdin)\nmlr: field c\nmlr: exiting due to data error\n", exception.StandardErrorText);
    }

    private sealed class NamesWriter : IRecordWriter
    {
        public void WriteRecord(MillerMap record, TextWriter output) => output.Write(string.Join(',', record.Names));

        public void EndOfStream(TextWriter output)
        {
        }
    }
}
