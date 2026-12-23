namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class CaseVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-u" }, "AB É=STRASSE ÉA,XY=0XFF G\n")]
    [DataRow(new[] { "-l" }, "ab é=straße éa,xy=0xff g\n")]
    [DataRow(new[] { "-s" }, "Ab é=Straße éa,Xy=0xff g\n")]
    [DataRow(new[] { "-t" }, "Ab É=Straße Éa,Xy=0Xff G\n")]
    [DataRow(new[] { "-u", "-k" }, "AB É=straße Éa,XY=0xff g\n")]
    [DataRow(new[] { "-u", "-v" }, "aB é=STRASSE ÉA,xY=0XFF G\n")]
    [DataRow(new[] { "-u", "-l", "-f", "xY,none" }, "aB é=straße Éa,xy=0xff g\n", DisplayName = "the last style wins")]
    public void Run_Flags_ChangesLetterCase(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(CaseVerb.Entry).Run("aB é=straße Éa,xY=0xff g", flags));

    [TestMethod]
    public void Run_Number_StaysAsItIs() => Assert.AreEqual("A=0xff\n", new VerbTestRun(CaseVerb.Entry).Run("a=0xff", "-u"));

    [TestMethod]
    public void Construct_NoStyle_StopsWithMillersMessage()
    {
        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => new VerbTestRun(CaseVerb.Entry).Run("a=1", "-f", "a"));

        Assert.AreEqual("mlr case: case option must be specified using one of -u, -l, -s, -t\n", exception.StandardErrorText);
    }

    [TestMethod]
    public void Parse_NamesMissing_IsRefused() =>
        Assert.AreEqual("mlr case: option \"-f\" missing argument(s)\n", new VerbTestRun(CaseVerb.Entry).Parse("-f").StandardError);
}
