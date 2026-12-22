namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>
/// <c>put</c>'s and <c>filter</c>'s flags end to end. Every expected text was measured with the
/// pinned mlr 6.24.0 over <see cref="DslRun.Input"/>, except where a test says snip has not ported a flag yet.
/// </summary>
[TestClass]
public sealed class DslVerbsTests
{
    private const string AllRecords = "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n";

    [TestMethod]
    public void AllListsPutAndFilter()
    {
        CollectionAssert.AreEqual(new[] { "put", "filter" }, DslVerbs.All.Select(verb => verb.Name).ToArray());
        Assert.AreSame(DslVerbs.Put.Usage, PutUsage.Text);
        Assert.AreSame(DslVerbs.Filter.Usage, FilterUsage.Text);
    }

    [TestMethod]
    [DataRow("put", "-h")]
    [DataRow("put", "--help")]
    [DataRow("filter", "-h")]
    [DataRow("filter", "--help")]
    public void HelpPrintsTheMeasuredUsage(string verb, string flag)
    {
        (string output, string error, int exitCode) = DslRun.Run([verb, flag]);

        Assert.AreEqual(verb == "put" ? MeasuredPutHelpStart : MeasuredFilterHelpStart, output[..output.IndexOf('\n', StringComparison.Ordinal)]);
        Assert.AreEqual(verb == "put" ? 78 : 84, output.Count(character => character == '\n'));
        Assert.EndsWith("See also https://miller.readthedocs.io/reference-dsl for more context.\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "put", "-Q", "1" }, "mlr put: option not recognized\n")]
    [DataRow(new[] { "put" }, "mlr put: expression or -f/-e is required\n")]
    [DataRow(new[] { "filter", "-f" }, "mlr filter: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "put", "-s" }, "mlr put: option \"-s\" missing argument(s)\n")]
    [DataRow(new[] { "put", "-f", "nosuch.mlr" }, "mlr put: cannot load DSL expression from file \"nosuch.mlr\": GetFileAttributesEx nosuch.mlr: The system cannot find the file specified.\n")]
    [DataRow(new[] { "put", "-s", "x", "true" }, "mlr: missing \"=\" in preset expression \"x\"\n")]
    [DataRow(new[] { "put", "--", "$y = 1" }, "mlr: cannot parse DSL expression.\nmlr: parse error: unexpected EOF (\"\")\n")]
    [DataRow(new[] { "put", "--explain", "break" }, "mlr: break statements are only valid within for/do/while loops\n")]
    public void BadCommandLinesFailWithMlrsMessage(string[] arguments, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(arguments);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void ProgramFilesAndExpressionsRunInOrder()
    {
        DslTestEnvironment fakes = new();
        fakes.ProgramFiles["prog.mlr"] = ["$y = 1\n"];
        fakes.ProgramFiles["dir"] = ["$o = 2\n", "$p = 1\n"];

        Assert.AreEqual(
            "a=1,b=2,c=hello,y=1,z=2\na=3,b=,c=world,y=1,z=2\na=5,b=x7,c=abc,y=1,z=2\n",
            DslRun.Run(["put", "-f", "prog.mlr", "-e", "$z = 2"], fakes: fakes).Output);
        Assert.AreEqual(
            "a=1,b=2,c=hello,o=2,p=1\na=3,b=,c=world,o=2,p=1\na=5,b=x7,c=abc,o=2,p=1\n",
            DslRun.Run(["put", "-f", "dir"], fakes: new DslTestEnvironment { ProgramFiles = { ["dir"] = ["$o = 2\n", "$p = 1\n"] } }).Output);
    }

    [TestMethod]
    public void AnExpressionFlagLeavesTheNextArgumentAlone()
    {
        DslTestEnvironment fakes = new();
        DslVerbParse parse = DslVerbs.Put.Parse(["put", "-e", "$y = 1", "in.dkvp"], 0, fakes.Environment);

        Assert.AreEqual(DslVerbParseOutcome.Parsed, parse.Outcome);
        Assert.AreEqual(3, parse.End);
    }

    [TestMethod]
    public void PresetsAreInferredOutOfStreamVariables()
    {
        (string output, _, int exitCode) = DslRun.Run(["put", "-q", "-s", "x=0x10", "-s", "y=abc=d", "print @x . typeof(@x) . @y"]);

        Assert.AreEqual("0x10intabc=d\n0x10intabc=d\n0x10intabc=d\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "put", "-x", "filter $a > 2" }, "a=1,b=2,c=hello\n")]
    [DataRow(new[] { "filter", "-x", "$a > 2" }, "a=1,b=2,c=hello\n")]
    [DataRow(new[] { "put", "-S", "-F", "-q", "$y = 1" }, "")]
    [DataRow(new[] { "put", "'$y = 1'" }, "a=1,b=2,c=hello,y=1\na=3,b=,c=world,y=1\na=5,b=x7,c=abc,y=1\n")]
    public void RecordFlagsMatchMlr(string[] arguments, string expectedOutput)
    {
        (string output, string error, _) = DslRun.Run(arguments);

        Assert.AreEqual(expectedOutput, output + error);
    }

    [TestMethod]
    public void TreeFlagsPrintAndExitAfterParse()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-X", "-d", "-D", "$y = 1;"]);

        Assert.AreEqual("(block\n    (= $y 1)\n)\n\n(block (= $y 1))\n\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void VerbosePrintsEachStringUntilOneFails()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-v", "-e", "$y = 1", "-e", "break"]);

        Assert.AreEqual(
            "DSL EXPRESSION:\n$y = 1\n\nAST:\n\"block\" [tt:block] [nt:StatementBlock]\n    \"=\" [tt:equals] [nt:Assignment]\n"
            + "        \"$y\" [tt:field_name] [nt:DirectFieldValue]\n        \"1\" [tt:int_literal] [nt:int_literal]\n\n"
            + "DSL EXPRESSION:\nbreak\n\nAST:\n\"block\" [tt:block] [nt:StatementBlock]\n    \"break\" [tt:kw_break] [nt:BreakStatement]\n\n",
            output);
        Assert.AreEqual("mlr: break statements are only valid within for/do/while loops\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("x[1:2] = 3", "break", "mlr: at CST BuildAssignableNode: unhandled AST node ArraySliceLoHi\n")]
    [DataRow("break", "return", "mlr: break statements are only valid within for/do/while loops\n")]
    [DataRow("break", "1 +", "mlr: break statements are only valid within for/do/while loops\n")]
    [DataRow("call s(1)", "break", "mlr: break statements are only valid within for/do/while loops\n")]
    public void EachStringIsCheckedAndCompiledBeforeTheNextIsParsed(string first, string second, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-e", first, "-e", second]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void EchoAndTreeFlagsPrintBeforeTheRecords()
    {
        (string output, _, _) = DslRun.Run(["put", "-E", "-p", "end{print 3}"], input: null);

        Assert.AreEqual(
            "DSL EXPRESSION:\nend{print 3}\n\nAST:\n\"block\" [tt:block] [nt:StatementBlock]\n    \"end\" [tt:kw_end] [nt:EndBlock]\n"
            + "        \"block\" [tt:block] [nt:StatementBlockInBraces]\n            \"block\" [tt:block] [nt:StatementBlock]\n"
            + "                \"print\" [tt:kw_print] [nt:PrintStatement]\n                    \"3\" [tt:int_literal] [nt:int_literal]\n\n3\n",
            output);
    }

    [TestMethod]
    [DataRow(new[] { "filter", "--explain", "true" }, "mlr filter: DSL expression is valid.\n", "")]
    [DataRow(new[] { "put", "-X", "func f() {} func f() {}" }, "", "")]
    [DataRow(new[] { "put", "-X", "$y = " }, "", "mlr: cannot parse DSL expression.\n")]
    public void ExplainAndExitAfterParseExitZero(string[] arguments, string expectedOutput, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(arguments);

        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void AnEmptyFilterIsRefusedButAnEmptyPutPassesRecords(string program)
    {
        Assert.AreEqual((string.Empty, "mlr: filter statement must not be empty\n", 1), DslRun.Run(["filter", program]));
        Assert.AreEqual((AllRecords, string.Empty, 0), DslRun.Run(["put", program]));
    }

    [TestMethod]
    public void NullArgumentsAreRefused()
    {
        DslTestEnvironment fakes = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => DslVerbs.Put.Parse(null!, 0, fakes.Environment));
        Assert.ThrowsExactly<ArgumentNullException>(() => DslVerbs.Filter.Parse([], 0, null!));
    }

    private const string MeasuredPutHelpStart = "Usage: mlr put [options] {DSL expression}";

    private const string MeasuredFilterHelpStart = "Usage: mlr filter [options] {DSL expression}";
}
