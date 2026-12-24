using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Output;

/// <summary>Every message is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class TeeVerbTests
{
    private const string Records = "a=1\na=2\n";

    [TestMethod]
    [DataRow(new[] { "x" }, "x", "[a=1|a=2]", DisplayName = "write")]
    [DataRow(new[] { "-a", "x" }, "x", "old[a=1|a=2]", DisplayName = "append")]
    [DataRow(new[] { "-p", "x" }, "| x", "[a=1|a=2]", DisplayName = "command")]
    [DataRow(new[] { "-a", "-p", "x" }, "| x", "[a=1|a=2]", DisplayName = "the last of -a and -p counts: command")]
    [DataRow(new[] { "-p", "-a", "x" }, "x", "old[a=1|a=2]", DisplayName = "the last of -a and -p counts: append")]
    public void Run_Target_GetsEveryRecordAndPassesItOn(string[] arguments, string target, string expected)
    {
        OutputVerbRun run = new(TeeVerb.Entry);
        run.Outputs.Files["x"] = "old";

        Assert.AreEqual(Records, run.Run(Records, arguments));

        Assert.AreEqual(expected, run.Outputs.Files[target]);
        Assert.AreEqual(0, run.Outputs.OpenCount);
    }

    [TestMethod]
    public void Run_Command_IsTheArgumentAloneWhateverTheRecordsHold()
    {
        OutputVerbRun run = new(TeeVerb.Entry);

        run.Run("a=; rm x\na=$(y)\n", "-p", "sort -r");

        CollectionAssert.AreEqual(new[] { "sort -r" }, run.Outputs.Commands);
    }

    [TestMethod]
    public void Run_NoRecords_StillOpensTheFile()
    {
        OutputVerbRun run = new(TeeVerb.Entry);

        run.Run(string.Empty, "x");

        Assert.AreEqual("[]", run.Outputs.Files["x"]);
    }

    [TestMethod]
    public void TransformRecord_RecordChangedLater_IsWrittenAsItWas()
    {
        OutputVerbRun run = new(TeeVerb.Entry);
        IRecordTransformer tee = run.Parse("x").Construct!(run.Outputs, new VerbTestRun(new VerbEntry("tee", string.Empty, (_, _) => null!)).Surroundings());
        MillerMap record = new();
        record.Put("a", MillerValue.FromInt(1));
        RecordListSink sink = new();

        tee.TransformRecord(record, new RecordContext { RecordNumber = 1, FileRecordNumber = 1, FileName = "x", FileNumber = 1 }, sink);
        record.Put("a", MillerValue.FromInt(2));
        tee.EndOfStream(new RecordContext { RecordNumber = 1, FileRecordNumber = 1, FileName = "x", FileNumber = 1 }, sink);

        Assert.AreEqual("[a=1]", run.Outputs.Files["x"]);
    }

    [TestMethod]
    [DataRow(new[] { "bad" }, "mlr: open bad: no such file or directory\n", DisplayName = "cannot be opened")]
    [DataRow(new[] { "full" }, "mlr: error closing tee \"> full\":\nfull is full\n", DisplayName = "file does not take every record")]
    [DataRow(new[] { "-a", "full" }, "mlr: error closing tee \">> full\":\nfull is full\n", DisplayName = "appended file does not take every record")]
    [DataRow(new[] { "-p", "full" }, "mlr: error closing tee \"| full\":\n| full is full\n", DisplayName = "command does not take every record")]
    [DataRow(new[] { "format" }, "mlr: error writing to tee \"> format\":\noutput file format \"nosuch\" not found\n", DisplayName = "no such format")]
    public void Run_Failure_StopsWithMillersMessage(string[] arguments, string expected)
    {
        OutputVerbStoppedException exception = new OutputVerbRun(TeeVerb.Entry).Fail(Records, arguments);

        Assert.AreEqual((expected, 1), (exception.StandardErrorText, exception.ExitCode));
    }

    [TestMethod]
    [DataRow(new string[0], "mlr tee: filename or command required\n")]
    [DataRow(new[] { "-p" }, "mlr tee: filename or command required\n")]
    [DataRow(new[] { "-q", "x" }, "mlr tee: option \"-q\" not recognized\n")]
    [DataRow(new[] { "-o" }, "mlr: option \"-o\" missing argument(s).\n")]
    public void Parse_BadArguments_AreRefused(string[] arguments, string expected) =>
        Assert.AreEqual(expected, new OutputVerbRun(TeeVerb.Entry).Parse(arguments).Stop!.StandardError);

    [TestMethod]
    [DataRow("-h")]
    [DataRow("--help")]
    public void Parse_Help_GivesTheUsage(string flag) =>
        Assert.AreEqual(TeeVerb.Entry.Usage, new OutputVerbRun(TeeVerb.Entry).Parse(flag).Stop!.StandardOutput);

    [TestMethod]
    public void Parse_MainFlags_AreKeptWithTheirValuesForTheWriter()
    {
        OutputVerbParse parse = new OutputVerbRun(TeeVerb.Entry).Parse("--ojson", "-a", "-o", "csv", "x", "then");

        CollectionAssert.AreEqual(new[] { "--ojson", "-o", "csv" }, parse.WriterFlags.ToArray());
        Assert.AreEqual(6, parse.NextArgumentIndex);
    }
}
