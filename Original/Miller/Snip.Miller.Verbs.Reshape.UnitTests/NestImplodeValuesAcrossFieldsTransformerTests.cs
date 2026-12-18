using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestImplodeValuesAcrossFieldsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --implode --values --across-fields -f x", "imploded", "y=d,x=a;b\nx=c,y=d\ny=e\nx=z", "y=string,x=string\nx=string,y=string\ny=string\nx=string")]
    [DataRow("nest --implode --values --across-fields -f nosuch", "imploded", "x_1=a,y=d,x_2=b\nx_1=c,y=d\ny=e\nx_3=z", "x_1=string,y=string,x_2=string\nx_1=string,y=string\ny=string\nx_3=string")]
    [DataRow("nest --implode --values --across-fields -f x", "matching", "y=,x=a;;c\ny=d\nq=1,x=", "y=empty,x=string\ny=string\nq=int,x=empty")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
