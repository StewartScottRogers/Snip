using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Options;

namespace Snip.Miller;

[TestClass]
public sealed class MillerRedirectRecordWritersTests
{
    private const string BothRecords = "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n";

    [TestMethod]
    public void Create_TeeToAFile_WritesEachFileWithTheMainFormat()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "put", "-q", "tee > $a.\".csv\", $*", "in.csv");

        Assert.AreEqual((0, string.Empty), (exitCode, output));
        Assert.AreEqual("[\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n", system.Files.Files["1.csv"]);
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--ocsv", "put", "-q", "tee > stdout, $*", "in.csv" }, "a,b\n1,2\n3,4\n", DisplayName = "main format")]
    [DataRow(new[] { "--icsv", "--ojson", "put", "--ocsv", "-q", "tee > stdout, $*", "in.csv" }, "a,b\n1,2\n3,4\n", DisplayName = "put's own format")]
    [DataRow(new[] { "--icsv", "--ojson", "put", "--ofs", "-q", "tee > stdout, $*", "in.csv" }, BothRecords + BothRecords, DisplayName = "ahead of the held records")]
    [DataRow(new[] { "--icsv", "--opprint", "put", "-q", "emit > stdout, mapsum($*, {\"m\":{\"x\":1}})", "in.csv" }, "a b m.x\n1 2 1\n3 4 1\n", DisplayName = "emit flattens")]
    [DataRow(new[] { "--icsv", "--oyaml", "put", "-q", "tee > stdout, $*", "in.csv" }, "- a: 1\n  b: 2\n- a: 3\n  b: 4\n[]\n", DisplayName = "YAML list, then the main output's")]
    [DataRow(new[] { "--icsv", "--oyaml", "--no-yarray", "put", "-q", "tee > stdout, $*", "in.csv" }, "a: 1\nb: 2\n---\na: 3\nb: 4\n", DisplayName = "main YAML without a list")]
    [DataRow(new[] { "--icsv", "--ojson", "put", "-q", "emit > stdout, mapsum($*, {\"m\":{\"x\":1}})", "in.csv" }, "[\n{\n  \"a\": 1,\n  \"b\": 2,\n  \"m\": {\n    \"x\": 1\n  }\n},\n{\n  \"a\": 3,\n  \"b\": 4,\n  \"m\": {\n    \"x\": 1\n  }\n}\n]\n", DisplayName = "JSON nests")]
    [DataRow(new[] { "--icsv", "--ocsv", "put", "-q", "$m={\"x\":1}; tee > stdout, $*", "in.csv" }, "a,b,m\n1,2,\"{\n  \"\"x\"\": 1\n}\"\n3,4,\"{\n  \"\"x\"\": 1\n}\"\n", DisplayName = "tee writes maps as JSON")]
    public void Create_RedirectToStandardOutput_GivesMillersOutput(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Create_TeeToStandardError_WritesThere()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "put", "-q", "tee > stderr, $*", "in.csv");

        Assert.AreEqual((0, string.Empty, BothRecords), (exitCode, output, error));
    }

    [TestMethod]
    public void Create_FileThatCannotBeOpened_GivesGosOpenError()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "put", "-q", "tee > \"nodir/x.csv\", $*", "in.csv");

        Assert.AreEqual((1, string.Empty, "mlr: open nodir/x.csv: The system cannot find the path specified.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Create_PrintToAPipe_StartsTheCommandOnce()
    {
        FakeMillerSystem system = new();

        (int exitCode, _, _) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", "put", "-q", "print | \"sort\", $a", "in.csv");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(("sort", "1\n3\n"), system.Pipes.Single());
    }

    [TestMethod]
    [DataRow("put", "tee > stdout, $*", DisplayName = "put, tee")]
    [DataRow("put", "emit > stderr, $*", DisplayName = "put, emit")]
    [DataRow("filter", "tee > stdout, $*; true", DisplayName = "filter, tee")]
    public void Create_RedirectToAnUnportedFormat_AnswersNotYetPortedOnceAndExitsTwo(string verb, string program)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", verb, "--orecutils", "-q", program, "in.csv");

        Assert.AreEqual((2, string.Empty, "snip data: the recutils format is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Create_UnportedFormat_ThrowsNotYetPortedWithExitCodeTwo()
    {
        MillerRedirectRecordWriters writers = NewWriters();

        MillerDslException exception = Assert.ThrowsExactly<MillerDslException>(() => writers.Create(["--orecutils"]));

        Assert.AreEqual(("snip data: the recutils format is not yet ported from Miller.\n", 2), (exception.StandardErrorText, exception.ExitCode));
    }

    [TestMethod]
    public void Create_UnknownFormat_ThrowsMillersMessage()
    {
        MillerRedirectRecordWriters writers = NewWriters();

        FormatException exception = Assert.ThrowsExactly<FormatException>(() => writers.Create(["-o", "nosuch"]));

        Assert.AreEqual("mlr: output file format \"nosuch\" not found", exception.Message);
    }

    [TestMethod]
    public void Create_JsonWriter_HasNoFlattenSeparator()
    {
        MillerRedirectRecordWriters writers = NewWriters();

        Assert.IsNull(writers.Create(["--ojson"]).FlattenSeparator);
        Assert.AreEqual(".", writers.Create(["--ocsv"]).FlattenSeparator);
    }

    [TestMethod]
    public void ParseWriterFlag_MainFlagOrNot_GivesItsEndOrMinusOne()
    {
        MillerRedirectRecordWriters writers = NewWriters();

        Assert.AreEqual(2, writers.ParseWriterFlag(["put", "--ojson", "$x=1"], 1));
        Assert.AreEqual(-1, writers.ParseWriterFlag(["put", "-q"], 1));
    }

    [TestMethod]
    public void ParseWriterFlag_MissingValue_ThrowsMillersMessage()
    {
        MillerRedirectRecordWriters writers = NewWriters();

        MillerDslException exception = Assert.ThrowsExactly<MillerDslException>(() => writers.ParseWriterFlag(["put", "--ofs"], 1));

        Assert.AreEqual("mlr: option \"--ofs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.\n", exception.StandardErrorText);
    }

    private static MillerRedirectRecordWriters NewWriters()
    {
        MillerFunctionRegistry functions = MillerFunctionRegistrars.CreateRegistry();
        FakeMillerSystem system = new();
        MillerFunctionContext context = new(TimeProvider.System, system, system, system.Files);
        return new MillerRedirectRecordWriters(new MillerOptions(), system.Files.ReadText, new MillerCollectionText(functions, context));
    }
}
