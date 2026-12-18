using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class NestImplodeValuesAcrossRecordsTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("nest --ivar ; -f x", "grouped", "z=1\nx=1;3;4,y=2\nx=6,y=3\nx=5", "z=int\nx=string,y=int\nx=string,y=int\nx=string")]
    [DataRow("nest --ivar pipe -f x", "grouped", "z=1\nx=1|3|4,y=2\nx=6,y=3\nx=5", "z=int\nx=string,y=int\nx=string,y=int\nx=string")]
    [DataRow("nest -i -v -R -f y", "grouped", "x=5\nz=1\nx=1,y=2\nx=3,y=2\ny=2,x=4\nx=6,y=3", "x=int\nz=int\nx=int,y=string\nx=int,y=string\ny=string,x=int\nx=int,y=string")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
