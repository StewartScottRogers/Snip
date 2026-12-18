using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestExplodeValuesAcrossRecordsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --explode --values --across-records -f x", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\nx=,y=e\ny=f\nx=p:1,y=g\nx=q,y=g\nx=r:2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest --explode --values --across-records -r ^[xy]$", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\nx=,y=e\ny=f\nx=p:1,y=g\nx=q,y=g\nx=r:2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest --explode --values --across-records -r ^nosuch$", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string")]
    [DataRow("nest -e -v -R --nested-fs semicolon -P colon -f x", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\nx=,y=e\ny=f\nx=p:1,y=g\nx=q,y=g\nx=r:2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest -e -v -R -S  -f x", "nested", "x=a,y=d\nx=;,y=d\nx=b,y=d\nx=;,y=d\nx=c,y=d\ny=f\nx=p,y=g\nx=:,y=g\nx=1,y=g\nx=;,y=g\nx=q,y=g\nx=;,y=g\nx=r,y=g\nx=:,y=g\nx=2,y=g\nx=:,y=g\nx=3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest --evar ; -f x", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\nx=,y=e\ny=f\nx=p:1,y=g\nx=q,y=g\nx=r:2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest --evar  -f x", "nested", "x=a,y=d\nx=b,y=d\nx=c,y=d\nx=,y=e\ny=f\nx=p:1,y=g\nx=q,y=g\nx=r:2:3,y=g", "x=string,y=string\nx=string,y=string\nx=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    [DataRow("nest --evar : --values --pairs -f x", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p,y=g\nx=1;q;r,y=g\nx=2,y=g\nx=3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string\nx=string,y=string\nx=string,y=string\nx=string,y=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
