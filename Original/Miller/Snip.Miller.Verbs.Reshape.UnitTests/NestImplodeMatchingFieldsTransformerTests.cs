using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestImplodeMatchingFieldsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --implode --values --across-fields -r ^x_", "imploded", "^x_=a;b,y=d\n^x_=c,y=d\ny=e\n^x_=z", "^x_=string,y=string\n^x_=string,y=string\ny=string\n^x_=string")]
    [DataRow("nest --implode --values --across-fields -r ^x_ -o out", "imploded", "out=a;b,y=d\nout=c,y=d\ny=e\nout=z", "out=string,y=string\nout=string,y=string\ny=string\nout=string")]
    [DataRow("nest --implode --values --across-fields -r ^x_ -o x_1", "imploded", "x_1=a;b,y=d\nx_1=c,y=d\ny=e\nx_1=z", "x_1=string,y=string\nx_1=string,y=string\ny=string\nx_1=string")]
    [DataRow("nest --implode --values --across-fields -r ^x_", "matching", "^x_=a;c,y=\ny=d\nq=1,^x_=", "^x_=string,y=empty\ny=string\nq=int,^x_=empty")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
