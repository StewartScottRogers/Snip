using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestExplodePairsAcrossFieldsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --explode --pairs --across-fields -f y", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string")]
    [DataRow("nest --explode --pairs --across-fields -r ^nosuch$", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string")]
    [DataRow("nest -e -p -F -S  -P  -f y", "nested", "x=a;b;c,y=d\nx=,y=e\ny=f\nx=p:1;q;r:2:3,y=g", "x=string,y=string\nx=empty,y=string\ny=string\nx=string,y=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }

    [TestMethod]
    public void TransformRecord_PiecesSharingAName_KeepsOneFieldOfIt()
    {
        // mlr 6.24.0 gives x=a,x=b,x=c,y=d: Go's record keeps three fields named x. A Miller record here
        // holds one field per name, so the last piece wins in the first one's place (ADR-0124).
        IReadOnlyList<MillerMap> records = VerbHarness.Run("nest -e -p -F --nested-ps = -f x", "x=a;b;c,y=d");

        Assert.AreEqual("x=c,y=d", DkvpText.Write(records));
    }
}
