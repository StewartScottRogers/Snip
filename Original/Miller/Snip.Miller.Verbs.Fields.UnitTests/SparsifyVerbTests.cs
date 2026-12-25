namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SparsifyVerbTests
{
    [TestMethod]
    [DataRow(new string[0], "a=1,c=3,e=X\n")]
    [DataRow(new[] { "-s", "X" }, "a=1,b=,c=3,d=\n")]
    [DataRow(new[] { "-s", "3" }, "a=1,b=,d=,e=X\n")]
    [DataRow(new[] { "-f", "a,b" }, "a=1,c=3,d=,e=X\n")]
    [DataRow(new[] { "-f", "" }, "a=1,b=,c=3,d=,e=X\n")]
    public void Run_Flags_DropsTheFiller(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SparsifyVerb.Entry).Run("a=1,b=,c=3,d=,e=X", flags));

    [TestMethod]
    public void Run_EmptyMap_IsTheTextOfItsJson() =>
        Assert.AreEqual(0, TransformerRun.On(SparsifyVerb.Entry, TransformerRun.Map(("a", MillerValue.FromMap(new MillerMap()))), "-s", "{}").Count);

    [TestMethod]
    [DataRow("", 1)]
    [DataRow("(absent)", 0)]
    public void Run_Absent_IsTheTextMillerWritesForIt(string filler, int kept) =>
        Assert.AreEqual(kept, TransformerRun.On(SparsifyVerb.Entry, TransformerRun.Map(("a", MillerValue.Absent)), "-s", filler).Count);

    [TestMethod]
    [DataRow("-s")]
    [DataRow("-f")]
    public void Parse_FlagWithoutValue_IsRefused(string flag) =>
        Assert.AreEqual($"mlr sparsify: option \"{flag}\" missing argument(s)\n", new VerbTestRun(SparsifyVerb.Entry).Parse(flag).StandardError);
}
