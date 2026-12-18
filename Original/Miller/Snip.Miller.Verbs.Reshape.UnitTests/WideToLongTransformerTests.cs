using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class WideToLongTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("reshape -i x,y,nosuch -o key,value", "wide", "id=1,z=5,key=x,value=3\nid=1,z=5,key=y,value=4\nid=2,key=y,value=6\nid=3", "id=int,z=int,key=string,value=int\nid=int,z=int,key=string,value=int\nid=int,key=string,value=int\nid=int")]
    [DataRow("reshape -i y,x,y -o key,value", "wide", "id=1,z=5,key=y,value=4\nid=1,z=5,key=x,value=3\nid=2,key=y,value=6\nid=3", "id=int,z=int,key=string,value=int\nid=int,z=int,key=string,value=int\nid=int,key=string,value=int\nid=int")]
    [DataRow("reshape -i id -o id,v", "wide", "x=3,y=4,z=5,id=id,v=1\ny=6,id=id,v=2\nid=id,v=3", "x=int,y=int,z=int,id=string,v=int\ny=int,id=string,v=int\nid=string,v=int")]
    [DataRow("reshape -r ^[xz]$ -r y -o key,value", "wide", "id=1,key=x,value=3\nid=1,key=y,value=4\nid=1,key=z,value=5\nid=2,key=y,value=6\nid=3", "id=int,key=string,value=int\nid=int,key=string,value=int\nid=int,key=string,value=int\nid=int,key=string,value=int\nid=int")]
    [DataRow("reshape -r \"X\"i -o key,value", "wide", "id=1,y=4,z=5,key=x,value=3\nid=2,y=6\nid=3", "id=int,y=int,z=int,key=string,value=int\nid=int,y=int\nid=int")]
    [DataRow("reshape -r /^[XY]$/i -o key,value", "wide", "id=1,z=5,key=x,value=3\nid=1,z=5,key=y,value=4\nid=2,key=y,value=6\nid=3", "id=int,z=int,key=string,value=int\nid=int,z=int,key=string,value=int\nid=int,key=string,value=int\nid=int")]
    [DataRow("reshape -r \"^y$\" -o key,value", "wide", "id=1,x=3,z=5,key=y,value=4\nid=2,key=y,value=6\nid=3", "id=int,x=int,z=int,key=string,value=int\nid=int,key=string,value=int\nid=int")]
    [DataRow("reshape -i nosuch -o key,value", "wide", "id=1,x=3,y=4,z=5\nid=2,y=6\nid=3", "id=int,x=int,y=int,z=int\nid=int,y=int\nid=int")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
