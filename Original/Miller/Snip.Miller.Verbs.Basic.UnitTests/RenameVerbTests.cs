namespace Snip.Miller.Verbs.Basic;

[TestClass]
public sealed class RenameVerbTests
{
    [TestMethod]
    [DataRow(new[] { "a,A,c,b" }, "A=1,b=3\nb=5,d=6\nabc=7,Abd=8,b=9\n")]
    [DataRow(new[] { "b,a,a,b" }, "a=1,c=3\na=5,d=6\nabc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "a,x,a,y" }, "y=1,b=2,c=3\nb=5,d=6\nabc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-r", "^a,X" }, "X=1,b=2,c=3\nb=5,d=6\nXbc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-r", "^(a)(b)?(.*)$,<\\3:\\1>" }, "<:a>=1,b=2,c=3\nb=5,d=6\n<c:a>=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-g", "a,ZZ" }, "ZZ=1,b=2,c=3\nb=5,d=6\nZZbc=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-g", "-r", "\"A\"i,Z" }, "Z=1,b=2,c=3\nb=5,d=6\nZbc=7,Zbd=8,c=9\n")]
    [DataRow(new[] { "-g", "(b)(c),$2$1" }, "a=1,b=2,c=3\nb=5,d=6\nacb=7,Abd=8,c=9\n")]
    [DataRow(new[] { "-g", "(b),\\1x" }, "a=1,\\1x=2,c=3\n\\1x=5,d=6\na\\1xc=7,A\\1xd=8,c=9\n")]
    [DataRow(new[] { "-r", "b,c" }, "a=1,c=2\nc=5,d=6\nacc=7,Acd=8,c=9\n")]
    [DataRow(new[] { "-r", ".,q" }, "q=3\nq=6\nqbc=7,qbd=8,q=9\n")]
    public void Parse_Names_GiveMillersRecords(string[] arguments, string expected)
    {
        string output = VerbRun.Output(RenameVerb.Verb, Fixtures.Mixed, arguments);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("x*,-", "-a-b-c-")]
    [DataRow("(?<w>b+),[${w}$w$$$9$-]", "a[bb$$-]c")]
    [DataRow("b,${1", "a${1c")]
    [DataRow("b,x$", "ax$c")]
    public void Parse_GlobalTemplates_ExpandAsGo(string pair, string expectedName)
    {
        string output = VerbRun.Output(RenameVerb.Verb, "abc=1\n", "-g", pair);

        Assert.AreEqual(expectedName + "=1\n", output);
    }

    [TestMethod]
    [DataRow(new string[0], "mlr rename: old1,new1,old2,new2,... required\n")]
    [DataRow(new[] { "a" }, "mlr rename: names string must have even length\n")]
    [DataRow(new[] { "-q", "a,b" }, "mlr rename: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-r", "(,x" }, "mlr: error parsing regexp: missing closing ): `(`\n")]
    [DataRow(new[] { "-g", "(,x" }, "mlr: error parsing regexp: missing closing ): `(`\n")]
    [DataRow(new[] { "-r", "a),x" }, "mlr: error parsing regexp: unexpected ): `a)`\n")]
    [DataRow(new[] { "-r", "[a,x" }, "mlr: error parsing regexp: missing closing ]: `[a`\n")]
    [DataRow(new[] { "-r", "a**,x" }, "mlr: error parsing regexp: invalid nested repetition operator: `**`\n")]
    [DataRow(new[] { "-r", "*a,x" }, "mlr: error parsing regexp: missing argument to repetition operator: `*`\n")]
    [DataRow(new[] { "-r", "x\\,x" }, "mlr: error parsing regexp: trailing backslash at end of expression: ``\n")]
    [DataRow(new[] { "-r", "\"(a\"i,x" }, "mlr: error parsing regexp: missing closing ): `(?i)(a`\n")]
    [DataRow(new[] { "-r", "(?=a),x" }, "mlr: error parsing regexp: invalid or unsupported Perl syntax: `(?=`\n")]
    public void Parse_BadArguments_GiveMillersMessage(string[] arguments, string expected)
    {
        VerbParse parse = VerbRun.Failure(RenameVerb.Verb, arguments);

        Assert.AreEqual(expected, parse.ErrorText);
    }

    [TestMethod]
    public void Usage_IsMillersHelpText()
    {
        Assert.AreEqual(MeasuredHelp.Rename, RenameVerb.Usage);
    }
}
