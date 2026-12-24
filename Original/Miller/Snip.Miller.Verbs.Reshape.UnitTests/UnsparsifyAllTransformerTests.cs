using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class UnsparsifyAllTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("unsparsify", "sparse", "a=1,b=,c=3\na=,b=2,c=\na=,b=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int,c=empty\na=empty,b=empty,c=empty\na=int,b=int,c=int")]
    [DataRow("unsparsify --fill-with X", "sparse", "a=1,b=,c=3\na=,b=2,c=X\na=X,b=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int,c=string\na=string,b=empty,c=empty\na=int,b=int,c=int")]
    [DataRow("unsparsify --fill-with 0", "sparse", "a=1,b=,c=3\na=,b=2,c=0\na=0,b=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int,c=string\na=string,b=empty,c=empty\na=int,b=int,c=int")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }

    // Measured: mlr 6.24.0 with then put -q 'print NR'.
    [TestMethod]
    public void EndOfStream_HeldRecords_GivesEachItsOwnContext()
    {
        UnsparsifyAllTransformer transformer = new(MillerValue.Empty);
        RecordNumberSink sink = new() { Current = Context(0) };
        foreach (MillerMap record in DkvpText.Read("k=a,x=3\nk=b\nz=5\n"))
        {
            sink.Current = Context(sink.Current.RecordNumber + 1);
            transformer.TransformRecord(record, sink.Current, sink);
        }

        transformer.EndOfStream(sink.Current, sink);

        Assert.AreEqual("1,2,3", sink.Numbers);
    }

    private static RecordContext Context(long number) => new() { RecordNumber = number, FileRecordNumber = number, FileName = "in.dkvp", FileNumber = 1 };
}
