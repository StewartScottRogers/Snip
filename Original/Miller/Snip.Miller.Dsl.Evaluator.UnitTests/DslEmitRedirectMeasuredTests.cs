namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// <c>emit</c>, <c>emitp</c> and <c>emitf</c> redirected with <c>&gt;</c>, <c>&gt;&gt;</c> and <c>|</c>,
/// each pinned to what mlr 6.24.0 printed and wrote over <see cref="DslRun.Input"/>.
/// </summary>
[TestClass]
public sealed class DslEmitRedirectMeasuredTests
{
    [TestMethod]
    public void EmitFamily_ToFilesAndStandardError_WritesEachInItsOwnWay()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(
            ["put", "-q", "@sum[$a][$c]=$b; end{emit > \"e1.txt\", @sum, \"a\"; emitp > \"e2.txt\", @sum; emitf > stderr, @sum}"], fakes: fakes);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("sum={\n  \"1\": {\n    \"hello\": 2\n  },\n  \"3\": {\n    \"world\": \"\"\n  },\n  \"5\": {\n    \"abc\": \"x7\"\n  }\n}\n", error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a=1,hello=2\na=3,world=\na=5,abc=x7\n", fakes.Files.Contents["e1.txt"]);
        Assert.AreEqual("sum.1.hello=2,sum.3.world=,sum.5.abc=x7\n", fakes.Files.Contents["e2.txt"]);
    }

    [TestMethod]
    public void Emit_InTheMainJsonFormat_WritesWithoutFlattening()
    {
        DslTestEnvironment fakes = new();
        fakes.RecordWriters.MainFormat = "json";

        (_, _, int exitCode) = DslRun.Run(["put", "-q", "@sum[$a][$c]=$b; end{emit > \"e.txt\", @sum, \"a\"}"], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "[\n{\n  \"a\": \"1\",\n  \"hello\": 2\n},\n{\n  \"a\": \"3\",\n  \"world\": \"\"\n},\n{\n  \"a\": \"5\",\n  \"abc\": \"x7\"\n}\n]\n",
            fakes.Files.Contents["e.txt"]);
    }

    [TestMethod]
    public void Emitp_WithTheVerbsJsonFlag_WritesTheNestedMap()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "--ojson", "-q", "@sum[$a][$c]=$b; end{emitp > \"e.txt\", @sum}"], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(
            "[\n{\n  \"sum\": {\n    \"1\": {\n      \"hello\": 2\n    },\n    \"3\": {\n      \"world\": \"\"\n    },\n    \"5\": {\n      \"abc\": \"x7\"\n    }\n  }\n}\n]\n",
            fakes.Files.Contents["e.txt"]);
    }

    [TestMethod]
    public void Emit_LashedToTheStandardStreams_WritesOneMergedRecordEach()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "@x=$a; @y=$b; end{emit > stdout, (@x, @y); emit > stderr, @x, @y}"]);

        Assert.AreEqual("x=5,y=x7\n", output);
        Assert.AreEqual("x=5,y=x7\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Emit_IndexedToStandardOutputAndAppendedToAFile_SplitsByTheName()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(
            ["put", "-q", "@s[$a]={\"x\":$b}; end{emit > stdout, @s, \"a\"; emitp >> \"e.txt\", @s, \"a\"}"], fakes: fakes);

        Assert.AreEqual("a=1,x=2\na=3,x=\na=5,x=x7\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("a=1,s.x=2\na=3,s.x=\na=5,s.x=x7\n", fakes.Files.Contents["e.txt"]);
    }

    [TestMethod]
    public void Emit_OfTheRecordToStandardOutput_WritesEachFieldAheadOfTheStream()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "emit > stdout, $*"]);

        Assert.AreEqual("a=1\nb=2\nc=hello\na=3\nb=\nc=world\na=5\nb=x7\nc=abc\na=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Emitf_WrittenThenAppended_WritesBothRecords()
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", "@x=$a; @y=$c; end{emitf > \"f.txt\", @x, @y; emitf >> \"f.txt\", @y}"], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual("x=5,y=abc\ny=abc\n", fakes.Files.Contents["f.txt"]);
    }

    [TestMethod]
    public void Emit_OfNoOutOfStreamVariables_OpensNoFile()
    {
        DslTestEnvironment fakes = new();

        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "emit > \"e.txt\", @*"], fakes: fakes);

        Assert.AreEqual(string.Empty, output + error);
        Assert.AreEqual(0, exitCode);
        Assert.IsEmpty(fakes.Files.Contents);
    }

    [TestMethod]
    public void Emit_RedirectedWithTwoNamesAndAString_IsALashedEmitOfTheString()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "@a[1]=2; end{emit > \"e.txt\", @a, @b, \"x\"}"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: lashed-emit node types must be local variables, field names, oosvars, or maps; got string_literal\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Emit_OfAFunctionsMapToStandardError_WritesTheMapAsTheRecord()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "emit > stderr, mapsum($*, {\"z\": 1})"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("a=1,b=2,c=hello,z=1\na=3,b=,c=world,z=1\na=5,b=x7,c=abc,z=1\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("$d = {\"x\":{\"y\":1}}; emit > \"e.txt\", $*", "a=1\nb=2\nc=hello\ny=1\na=3\nb=\nc=world\ny=1\na=5\nb=x7\nc=abc\ny=1\n")]
    [DataRow("$d={}; emit > \"e.txt\", mapsum($*, {\"e\":[]})", "a=1,b=2,c=hello,d={},e=[]\na=3,b=,c=world,d={},e=[]\na=5,b=x7,c=abc,d={},e=[]\n")]
    public void Emit_ToADkvpFile_FlattensNestedValues(string program, string expected)
    {
        DslTestEnvironment fakes = new();

        (_, _, int exitCode) = DslRun.Run(["put", "-q", program], fakes: fakes);

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(expected, fakes.Files.Contents["e.txt"]);
    }

    [TestMethod]
    [DataRow("@a[$a]=$b; @b[$a]=$c; end{emit > stdout, (@a, @b), \"k\"}", "k=1,a=2,b=hello\nk=3,a=,b=world\nk=5,a=x7,b=abc\n", "", 0)]
    [DataRow("emit > stdout, all", "", "", 0)]
    [DataRow("emit > stdout, \"x\", \"y\"", "", "mlr: lashed-emit node types must be local variables, field names, oosvars, or maps; got string_literal\n", 1)]
    [DataRow("@a[$a]=$b; end{emit > stdout, (@a), \"k\"}", "", "mlr: lashed-emit node types must be local variables, field names, oosvars, or maps; got Parenthesized\n", 1)]
    public void Emit_Redirected_SplitsEmittablesFromNamesAsMlrDoes(string program, string expectedOutput, string expectedError, int expectedExitCode)
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", program]);

        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    public void Emit_ToATargetThatIsNotAString_Stops()
    {
        (string output, string error, int exitCode) = DslRun.Run(["put", "-q", "emit > 1, $*"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("mlr: output redirection yielded int, not string\n", error);
        Assert.AreEqual(1, exitCode);
    }
}
