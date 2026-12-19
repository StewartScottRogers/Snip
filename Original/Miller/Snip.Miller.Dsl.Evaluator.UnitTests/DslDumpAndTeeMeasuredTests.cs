namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// <c>dump</c>, <c>edump</c> and <c>tee</c>, and <c>put</c>'s writer flags, each pinned to what mlr 6.24.0
/// printed and wrote over <see cref="DslRun.Input"/> (or with <c>-n</c>). Files and commands are fakes:
/// a file's text is what mlr left in it, a command's input is what <c>cat</c> echoed.
/// </summary>
[TestClass]
public sealed class DslDumpAndTeeMeasuredTests
{
    private const string Records = "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n";

    private const string JsonRecords =
        "[\n{\n  \"a\": 1,\n  \"b\": 2,\n  \"c\": \"hello\"\n},\n{\n  \"a\": 3,\n  \"b\": \"\",\n  \"c\": \"world\"\n},\n{\n  \"a\": 5,\n  \"b\": \"x7\",\n  \"c\": \"abc\"\n}\n]\n";

    [TestMethod]
    [DataRow("@sum += $a; end { dump }", "{\n  \"sum\": 9\n}\n")]
    [DataRow("@s[$a]=$b; end{dump}", "{\n  \"s\": {\n    \"1\": 2,\n    \"3\": \"\",\n    \"5\": \"x7\"\n  }\n}\n")]
    [DataRow("dump $a, $nosuch, \"x\"", "1\nx\n3\nx\n5\nx\n")]
    [DataRow("dump", "{}\n{}\n{}\n")]
    public void Dump_OverTheRecords_PrintsWhatMlrPrints(string program, string expected)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Dump_OfCollectionsAndText_EndsEachValueWithOneNewline()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "end{dump [1,{\"a\":2}], \"\", \"s\\n\", 3.5, {}}"], input: null);

        Assert.AreEqual("[\n  1,\n  {\n    \"a\": 2\n  }\n]\n\ns\n3.5\n{}\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("@s[$a]=$b; end{edump}", "{\n  \"s\": {\n    \"1\": 2,\n    \"3\": \"\",\n    \"5\": \"x7\"\n  }\n}\n")]
    [DataRow("edump $*", "{\n  \"a\": 1,\n  \"b\": 2,\n  \"c\": \"hello\"\n}\n{\n  \"a\": 3,\n  \"b\": \"\",\n  \"c\": \"world\"\n}\n{\n  \"a\": 5,\n  \"b\": \"x7\",\n  \"c\": \"abc\"\n}\n")]
    public void Edump_OverTheRecords_PrintsOnStandardError(string program, string expected)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expected, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Dump_Redirected_WritesTheFileAndTheStandardStreams()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(
            ["put", "end{@x=1; dump > \"d.txt\"; dump >> \"d.txt\", @x; dump > stderr, \"e\"; dump > stdout, \"o\"}"], input: null, fakes);

        Assert.AreEqual("o\n", output);
        Assert.AreEqual("e\n", error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("{\n  \"x\": 1\n}\n1\n", fakes.Files.Contents["d.txt"]);
    }

    [TestMethod]
    public void Dump_PipedToACommand_SendsItTheText()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "dump | \"cat\", $a"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(("cat", "1\n3\n5\n"), fakes.Pipes.Closed.Single());
    }

    [TestMethod]
    [DataRow("tee > \"t.txt\", $*")]
    [DataRow("tee >> \"t.txt\", $*")]
    public void Tee_ToAFile_WritesEachRecordInTheMainFormat(string program)
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Records, fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    public void Tee_ToAFileNamedByAField_WritesOneFilePerName()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "tee > $a.\".txt\", $*"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a=1,b=2,c=hello\n", fakes.Files.Contents["1.txt"]);
        Assert.AreEqual("a=3,b=,c=world\n", fakes.Files.Contents["3.txt"]);
        Assert.AreEqual("a=5,b=x7,c=abc\n", fakes.Files.Contents["5.txt"]);
    }

    [TestMethod]
    public void Tee_OfARecordHoldingAMap_WritesTheMapAsJson()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", "$d = {\"x\":1}; tee > \"t.txt\", $*"], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "a=1,b=2,c=hello,d={\n  \"x\": 1\n}\na=3,b=,c=world,d={\n  \"x\": 1\n}\na=5,b=x7,c=abc,d={\n  \"x\": 1\n}\n",
            fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    [DataRow("dkvp", new[] { "--ojson" }, JsonRecords)]
    [DataRow("dkvp", new[] { "-o", "json", "--jvstack" }, JsonRecords)]
    [DataRow("json", new string[0], JsonRecords)]
    [DataRow("json", new[] { "--ocsv" }, "a,b,c\n1,2,hello\n3,,world\n5,x7,abc\n")]
    [DataRow("dkvp", new[] { "--ojsonl" }, "{\"a\": 1, \"b\": 2, \"c\": \"hello\"}\n{\"a\": 3, \"b\": \"\", \"c\": \"world\"}\n{\"a\": 5, \"b\": \"x7\", \"c\": \"abc\"}\n")]
    [DataRow("dkvp", new[] { "--oxtab" }, "a 1\nb 2\nc hello\n\na 3\nb \nc world\n\na 5\nb x7\nc abc\n")]
    [DataRow("dkvp", new[] { "--icsv" }, Records)]
    [DataRow("dkvp", new[] { "--ofs", ";" }, "a=1;b=2;c=hello\na=3;b=;c=world\na=5;b=x7;c=abc\n")]
    public void Tee_WithTheVerbsWriterFlags_WritesTheirFormat(string mainFormat, string[] writerFlags, string expected)
    {
        DslTestEnvironment fakes = new();
        fakes.RecordWriters.MainFormat = mainFormat;

        (string output, string error, int exitCode) = DslRun.Run(["put", .. writerFlags, "-q", "tee > \"t.txt\", $*"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    public void Tee_InJson_KeepsNestedValuesUnflattened()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "--ojson", "-q", "$d = {\"x\":[1,2]}; tee > \"t.txt\", $*"], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "[\n{\n  \"a\": 1,\n  \"b\": 2,\n  \"c\": \"hello\",\n  \"d\": {\n    \"x\": [1, 2]\n  }\n},\n{\n  \"a\": 3,\n  \"b\": \"\",\n  \"c\": \"world\",\n  \"d\": {\n    \"x\": [1, 2]\n  }\n},\n{\n  \"a\": 5,\n  \"b\": \"x7\",\n  \"c\": \"abc\",\n  \"d\": {\n    \"x\": [1, 2]\n  }\n}\n]\n",
            fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    public void Filter_WithAWriterFlag_TeesInItsFormat()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["filter", "--ojson", "tee > \"t.txt\", $*; false"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(JsonRecords, fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    public void Filter_InvertedWithACsvFlag_TeesEveryRecordAsCsv()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["filter", "-x", "--ocsv", "tee > \"t.txt\", $*; true"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a,b,c\n1,2,hello\n3,,world\n5,x7,abc\n", fakes.Files.Contents["t.txt"]);
    }

    [TestMethod]
    public void Put_WithAWriterFlagMissingItsValue_FailsWithTheMainFlagMessage()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "--ofs"], input: null);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: option \"--ofs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow("tee > \"t.txt\", $*; tee > \"t.txt\", $*")]
    [DataRow("print > \"p.txt\", NR; tee > \"p.txt\", $*")]
    public void Tee_AfterAnotherStatementWritingTheSameFile_LeavesTheLaterHandlersText(string program)
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", program], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(Records, fakes.Files.Contents.Values.Single());
    }

    [TestMethod]
    public void Tee_ToStandardOutput_WritesAheadOfTheRecordStreamWhenItEnds()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "tee > stdout, $*; print \"p\""]);

        Assert.AreEqual(Records + "p\na=1,b=2,c=hello\np\na=3,b=,c=world\np\na=5,b=x7,c=abc\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Tee_ToStandardError_WritesTheRecordsThere()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "tee > stderr, $*"]);

        Assert.AreEqual(Records, output);
        Assert.AreEqual(Records, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Tee_PipedToACommand_SendsItTheRecords()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "tee | \"cat\", $*"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(("cat", Records), fakes.Pipes.Closed.Single());
    }

    [TestMethod]
    public void Tee_InAFunctionAnEndBlockCalls_MakesTheFunctionReturnError()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "func f() { tee > \"t.txt\", $*; return 1 } end { print f() }"], input: null);

        Assert.AreEqual("(error)\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("tee > $b, $*", "mlr: output redirection yielded int, not string\n")]
    [DataRow("tee > \"nodir/t.txt\", $*", "mlr: open nodir/t.txt: The system cannot find the path specified.\n")]
    public void Tee_ToATargetItCannotWrite_Stops(string program, string expectedError)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Tee_WithAnUnknownOutputFormat_LeavesTheFileEmptyAndStops()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-o", "nosuch", "-q", "tee > \"t.txt\", $*"], fakes: fakes);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: output file format \"nosuch\" not found\n", error);
        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(string.Empty, fakes.Files.Contents["t.txt"]);
    }
}
