namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class AltkvVerbTests
{
    [TestMethod]
    [DataRow("1=a,2=b,3=c,4=d", "a=b,c=d\n")]
    [DataRow("c=3,a=1,f=6", "3=1,2=6\n", DisplayName = "an odd count names the last by its place")]
    [DataRow("a=x", "1=x\n")]
    [DataRow("a=k,b=1,c=k,d=2", "k=2\n", DisplayName = "the later value wins")]
    public void Run_Values_PairsThem(string record, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(AltkvVerb.Entry).Run(record));

    [TestMethod]
    public void Run_MapAsName_GivesItsJsonOverSeveralLines()
    {
        MillerMap inner = TransformerRun.Map(("y", MillerValue.FromInt(1)));

        MillerMap paired = TransformerRun.On(AltkvVerb.Entry, TransformerRun.Map(("a", MillerValue.FromMap(inner)), ("b", MillerValue.FromArray([])), ("c", MillerValue.FromArray([])), ("d", MillerValue.Null)));

        Assert.AreSequenceEqual(new[] { "{\n  \"y\": 1\n}", "[]" }, paired.Names);
    }

    [TestMethod]
    public void Parse_UnknownFlag_WritesTheUsageFirst() =>
        Assert.AreEqual(AltkvVerb.Entry.Usage + "mlr altkv: option \"-q\" not recognized\n", new VerbTestRun(AltkvVerb.Entry).Parse("-q").StandardError);
}
