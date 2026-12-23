namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class UnspaceVerbTests
{
    [TestMethod]
    [DataRow(new string[0], "a_b=9,e__f=1_2,g_h=3\n", DisplayName = "a new name that is taken replaces the value there")]
    [DataRow(new[] { "-k" }, "a_b=9,e__f=1 2,g_h=3\n")]
    [DataRow(new[] { "-v" }, "a b=c_d,e  f=1_2,g h=3,a_b=9\n")]
    [DataRow(new[] { "-k", "-v" }, "a b=c_d,e  f=1_2,g h=3,a_b=9\n")]
    [DataRow(new[] { "-f", "X" }, "aXb=cXd,eXXf=1X2,gXh=3,a_b=9\n")]
    [DataRow(new[] { "-f", "" }, "ab=cd,ef=12,gh=3,a_b=9\n")]
    public void Run_Flags_ReplacesSpaces(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(UnspaceVerb.Entry).Run("a b=c d,e  f=1 2,g h=3,a_b=9", flags));

    [TestMethod]
    public void Run_TextThatBecomesANumber_StaysAString() =>
        Assert.AreEqual(MillerValueKind.String, TransformerRun.On(UnspaceVerb.Entry, TransformerRun.Map(("a", MillerValue.FromString("1 2"))), "-f", "").Get("a").Kind);

    [TestMethod]
    public void Parse_FillerMissing_IsRefused() =>
        Assert.AreEqual("mlr unspace: option \"-f\" missing argument(s)\n", new VerbTestRun(UnspaceVerb.Entry).Parse("-f").StandardError);
}
