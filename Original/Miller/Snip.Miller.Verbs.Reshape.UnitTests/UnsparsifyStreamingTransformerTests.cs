using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class UnsparsifyStreamingTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("unsparsify -f z,a,c", "sparse", "a=1,b=,c=3,z=\na=,b=2,z=,c=\nb=,c=,z=,a=\na=4,b=5,c=6,z=", "a=int,b=empty,c=int,z=empty\na=empty,b=int,z=empty,c=empty\nb=empty,c=empty,z=empty,a=empty\na=int,b=int,c=int,z=empty")]
    [DataRow("unsparsify -f z -f a", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=,a=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty,a=empty\na=int,b=int,c=int")]
    [DataRow("unsparsify -f ", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty\na=int,b=int,c=int")]
    [DataRow("unsparsify --fill-with X -f a,z", "sparse", "a=1,b=,c=3,z=X\na=,b=2,z=X\nb=,c=,a=X,z=X\na=4,b=5,c=6,z=X", "a=int,b=empty,c=int,z=string\na=empty,b=int,z=string\nb=empty,c=empty,a=string,z=string\na=int,b=int,c=int,z=string")]
    [DataRow("unsparsify --from-header", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty\na=int,b=int,c=int")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }

    // Measured: mlr --icsv --ojson --ragged unsparsify {flags} on header a,b,c with data lines 1,2 and 4,5,6,7,
    // whose records the reader gives as below; the last rows drop fields with put before unsparsify.
    [TestMethod]
    [DataRow("unsparsify --from-header", "a=1,b=2\na=4,b=5,c=6,4=7", "a=1,b=2,c=\na=4,b=5,c=6,4=7")]
    [DataRow("unsparsify --only-header", "a=1,b=2\na=4,b=5,c=6,4=7", "a=1,b=2,c=\na=4,b=5,c=6")]
    [DataRow("unsparsify --from-header -f z --fill-with X", "a=1,b=2\na=4,b=5,c=6,4=7", "a=1,b=2,c=X,z=X\na=4,b=5,c=6,4=7,z=X")]
    [DataRow("unsparsify --only-header", "b=2\nb=5,c=6,4=7", "a=,b=2,c=\na=,b=5,c=6")]
    [DataRow("unsparsify --only-header", "zz=1,b=2", "a=,b=2,c=")]
    public void TransformRecord_Header_FillsFromIt(string commandLine, string input, string expected)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, input, ["a", "b", "c"]);

        Assert.AreEqual(expected, DkvpText.Write(records));
    }
}
