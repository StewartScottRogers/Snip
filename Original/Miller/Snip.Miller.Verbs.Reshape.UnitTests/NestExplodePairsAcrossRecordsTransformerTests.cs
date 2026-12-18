using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestExplodePairsAcrossRecordsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --explode --pairs --across-records -f x", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\ny=f\np=1,y=g\nx=q,y=g\nr=2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\ny=string\np=string,y=string\nx=string,y=string\nr=string,y=string")]
    [DataRow("nest --explode --pairs --across-records -r ^x$", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\ny=f\np=1,y=g\nx=q,y=g\nr=2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\ny=string\np=string,y=string\nx=string,y=string\nr=string,y=string")]
    [DataRow("nest -e -p -R -S  -P  -f y", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
