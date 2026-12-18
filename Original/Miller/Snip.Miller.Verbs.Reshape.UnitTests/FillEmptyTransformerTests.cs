using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class FillEmptyTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("fill-empty", "sparse", "a=1,b=N/A,c=3\na=N/A,b=2\nb=N/A,c=N/A\na=4,b=5,c=6", "a=int,b=string,c=int\na=string,b=int\nb=string,c=string\na=int,b=int,c=int")]
    [DataRow("fill-empty -v 0", "sparse", "a=1,b=0,c=3\na=0,b=2\nb=0,c=0\na=4,b=5,c=6", "a=int,b=int,c=int\na=int,b=int\nb=int,c=int\na=int,b=int,c=int")]
    [DataRow("fill-empty -S -v 0", "sparse", "a=1,b=0,c=3\na=0,b=2\nb=0,c=0\na=4,b=5,c=6", "a=int,b=string,c=int\na=string,b=int\nb=string,c=string\na=int,b=int,c=int")]
    [DataRow("fill-empty -v 1.5", "sparse", "a=1,b=1.5,c=3\na=1.5,b=2\nb=1.5,c=1.5\na=4,b=5,c=6", "a=int,b=float,c=int\na=float,b=int\nb=float,c=float\na=int,b=int,c=int")]
    [DataRow("fill-empty -v X", "sparse", "a=1,b=X,c=3\na=X,b=2\nb=X,c=X\na=4,b=5,c=6", "a=int,b=string,c=int\na=string,b=int\nb=string,c=string\na=int,b=int,c=int")]
    [DataRow("fill-empty -v ", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty\na=int,b=int,c=int")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
