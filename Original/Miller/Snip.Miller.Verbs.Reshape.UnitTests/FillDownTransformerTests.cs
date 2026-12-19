using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

[TestClass]
public sealed class FillDownTransformerTests
{
    // Each row's records and types measured on mlr 6.24.0: mlr {command line} {fixture}, and again
    // with then put 'for (k,v in $*) { $[k] = typeof(v) }'.
    [TestMethod]
    [DataRow("fill-down -f a,b,c", "sparse", "a=1,b=,c=3\na=1,b=2,c=3\nb=2,c=3,a=1\na=4,b=5,c=6", "a=int,b=empty,c=int\na=int,b=int,c=int\nb=int,c=int,a=int\na=int,b=int,c=int")]
    [DataRow("fill-down -a -f a,b,c", "sparse", "a=1,b=,c=3\na=,b=2,c=3\nb=,c=,a=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int,c=int\nb=empty,c=empty,a=empty\na=int,b=int,c=int")]
    [DataRow("fill-down --only-if-absent -f c,a", "sparse", "a=1,b=,c=3\na=,b=2,c=3\nb=,c=,a=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int,c=int\nb=empty,c=empty,a=empty\na=int,b=int,c=int")]
    [DataRow("fill-down --all", "sparse", "a=1,b=,c=3\na=1,b=2\nb=2,c=3\na=4,b=5,c=6", "a=int,b=empty,c=int\na=int,b=int\nb=int,c=int\na=int,b=int,c=int")]
    [DataRow("fill-down --all -a", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty\na=int,b=int,c=int")]
    [DataRow("fill-down -f a --all", "sparse", "a=1,b=,c=3\na=1,b=2\nb=2,c=3\na=4,b=5,c=6", "a=int,b=empty,c=int\na=int,b=int\nb=int,c=int\na=int,b=int,c=int")]
    [DataRow("fill-down -f nosuch", "sparse", "a=1,b=,c=3\na=,b=2\nb=,c=\na=4,b=5,c=6", "a=int,b=empty,c=int\na=empty,b=int\nb=empty,c=empty\na=int,b=int,c=int")]
    public void TransformRecord_Fixture_GivesMlrsRecords(string commandLine, string fixture, string expected, string expectedTypes)
    {
        IReadOnlyList<MillerMap> records = VerbHarness.Run(commandLine, Fixtures.Get(fixture));

        Assert.AreEqual(expected, DkvpText.Write(records));
        Assert.AreEqual(expectedTypes, DkvpText.WriteTypes(records));
    }
}
