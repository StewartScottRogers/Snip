namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class HavingFieldsVerbTests
{
    [TestMethod]
    [DataRow(new[] { "--at-least", "a" }, "a=1,b=2,c=3\n")]
    [DataRow(new[] { "--which-are", "b,d" }, "b=5,d=6\n")]
    [DataRow(new[] { "--at-most", "a,b,c,d" }, "a=1,b=2,c=3\nb=5,d=6\n")]
    [DataRow(new[] { "--all-matching", "^[ab]" }, "")]
    [DataRow(new[] { "--all-matching", "^[a-d]" }, "a=1,b=2,c=3\nb=5,d=6\n")]
    [DataRow(new[] { "--any-matching", "\"^A\"i" }, "a=1,b=2,c=3\nabc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "--none-matching", "c" }, "b=5,d=6\n")]
    [DataRow(new[] { "--at-least", "a", "--any-matching", "d" }, "b=5,d=6\nabc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "--any-matching", "d", "--at-least", "a,b" }, "a=1,b=2,c=3\n")]
    [DataRow(new[] { "--at-least", "a,a" }, "")]
    [DataRow(new[] { "--at-least", "" }, "")]
    [DataRow(new[] { "--which-are", "a,b" }, "")]
    public void Parse_Criterion_PassesMillersRecords(string[] flags, string expected)
    {
        string output = VerbRun.Output(HavingFieldsVerb.Verb, Fixtures.Mixed, flags);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr having-fields: -a, -b, -n, or --any-matching/--all-matching/--none-matching is required\n")]
    [DataRow(new[] { "-q" }, "mlr having-fields: option \"-q\" not recognized\n")]
    [DataRow(new[] { "--at-least" }, "mlr having-fields: option \"--at-least\" missing argument(s)\n")]
    [DataRow(new[] { "--any-matching", "" }, "mlr having-fields: field names or regex required\n")]
    [DataRow(new[] { "--any-matching", "(" }, "mlr having-fields: cannot compile regex \"(\"\n")]
    public void Parse_BadFlag_GivesMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(HavingFieldsVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.HavingFields, HavingFieldsVerb.Usage);
    }
}
