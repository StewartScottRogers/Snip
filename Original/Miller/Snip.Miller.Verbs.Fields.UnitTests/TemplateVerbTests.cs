namespace Snip.Miller.Verbs.Fields;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class TemplateVerbTests
{
    [TestMethod]
    [DataRow(new[] { "-f", "a,b,c" }, "a=1,b=,c=3\n")]
    [DataRow(new[] { "--fill-with", "X", "-f", "z,c" }, "z=X,c=3\n")]
    [DataRow(new[] { "-f", "a,a" }, "a=1\n")]
    [DataRow(new[] { "-f", "" }, "\n")]
    [DataRow(new[] { "-t", "t.csv" }, "c=3,q=\n")]
    [DataRow(new[] { "-t", "t.csv", "-f", "f" }, "f=6\n", DisplayName = "the last names win")]
    public void Run_Names_GivesEveryRecordThoseFields(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(TemplateVerb.Entry) { Files = { ["t.csv"] = "c,q\n1,2\n" } }.Run("c=3,a=1,f=6", flags));

    [TestMethod]
    [DataRow(new[] { "-t", "nosuch.csv" }, "open nosuch.csv: no such file or directory")]
    [DataRow(new[] { "-t", "nosuch.csv", "-f", "a" }, "open nosuch.csv: no such file or directory")]
    [DataRow(new[] { "-t", "empty.csv" }, "EOF")]
    public void Construct_BadFile_StopsWithMillersMessage(string[] flags, string reason)
    {
        VerbTestRun run = new(TemplateVerb.Entry) { Files = { ["empty.csv"] = string.Empty } };

        VerbStoppedException exception = Assert.ThrowsExactly<VerbStoppedException>(() => run.Run("a=1", flags));

        Assert.AreEqual($"mlr template: cannot read template file: {reason}\n", exception.StandardErrorText);
    }

    [TestMethod]
    [DataRow(new string[0], "-f or -t is required")]
    [DataRow(new[] { "--fill-with", "x" }, "-f or -t is required")]
    [DataRow(new[] { "-f" }, "option \"-f\" missing argument(s)")]
    [DataRow(new[] { "-t" }, "option \"-t\" missing argument(s)")]
    [DataRow(new[] { "--fill-with" }, "option \"--fill-with\" missing argument(s)")]
    public void Parse_FlagMissing_IsRefused(string[] flags, string expected) =>
        Assert.AreEqual($"mlr template: {expected}\n", new VerbTestRun(TemplateVerb.Entry).Parse(flags).StandardError);
}
