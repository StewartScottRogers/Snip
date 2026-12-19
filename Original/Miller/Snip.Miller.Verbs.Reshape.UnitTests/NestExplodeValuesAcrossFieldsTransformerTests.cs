using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestExplodeValuesAcrossFieldsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --explode --values --across-fields -f x", "nested", "x_1=a,x_2=b,x_3=c,y=d\nx_1=,y=e\ny=f\nx_1=p:1,x_2=q,x_3=r:2:3,y=g", "x_1=string,x_2=string,x_3=string,y=string\nx_1=empty,y=string\ny=string\nx_1=string,x_2=string,x_3=string,y=string")]
    [DataRow("nest --explode --values --across-fields -r ^[xy]$", "nested", "x_1=a,x_2=b,x_3=c,y_1=d\nx_1=,y_1=e\ny_1=f\nx_1=p:1,x_2=q,x_3=r:2:3,y_1=g", "x_1=string,x_2=string,x_3=string,y_1=string\nx_1=empty,y_1=string\ny_1=string\nx_1=string,x_2=string,x_3=string,y_1=string")]
    [DataRow("nest -e -v -F -S  -f y", "nested", "x=a;b;c,y_1=d\nx=,y_1=e\ny_1=f\nx=p:1;q;r:2:3,y_1=g", "x=string,y_1=string\nx=empty,y_1=string\ny_1=string\nx=string,y_1=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
