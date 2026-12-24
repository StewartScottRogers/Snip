using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.VerbWiring;

/// <summary>A made-up verb, <c>probe</c>, run through <c>snip data</c> as a family's verb is: what it is given, and how it stops the run.</summary>
[TestClass]
public sealed class FamilyVerbAdapterTests
{
    private const string Usage = "Usage: mlr probe [options]\n";

    [TestMethod]
    public void TransformRecord_VerbStops_LosesTheOutputInFlightAndExitsOne()
    {
        (int exitCode, string output, string error) = Run(
            _ => new Probe((record, context, sink) =>
            {
                sink.Emit(record);
                if (context.RecordNumber == 2)
                {
                    throw new VerbStoppedException("mlr: couldn't parse \"\" as number.");
                }
            }),
            "--icsv", "--ojson", "probe", "in.csv");

        Assert.AreEqual((1, string.Empty, "mlr: couldn't parse \"\" as number."), (exitCode, output, error));
    }

    [TestMethod]
    public void EndOfStream_VerbStops_LosesTheOutputInFlightAndExitsOne()
    {
        (int exitCode, string output, string error) = Run(
            _ => new Probe((record, _, sink) => sink.Emit(record), (_, _) => throw new VerbStoppedException("mlr probe: no records\n")),
            "--icsv", "--ojson", "probe", "in.csv");

        Assert.AreEqual((1, string.Empty, "mlr probe: no records\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Build_VerbStops_EndsTheRunBeforeAnyInputIsRead()
    {
        (int exitCode, string output, string error) = Run(_ => throw new VerbStoppedException("mlr probe: bad\n"), "--icsv", "probe", "missing.csv");

        Assert.AreEqual((1, string.Empty, "mlr probe: bad\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("build")]
    [DataRow("record")]
    [DataRow("end")]
    public void Run_VerbStopsWithAnExitCode_ExitsWithIt(string where)
    {
        VerbStoppedException panic = new("panic: x\n") { ExitCode = 2 };

        (int exitCode, string output, string error) = Run(
            _ => where == "build" ? throw panic : new Probe((_, _, _) => ThrowWhen(where == "record", panic), (_, _) => ThrowWhen(where == "end", panic)),
            "--icsv", "--ojson", "probe", "in.csv");

        Assert.AreEqual((2, string.Empty, "panic: x\n"), (exitCode, output, error));
    }

    /// <summary>mlr's goroutine trace after the first line is left out (ADR-0124).</summary>
    [TestMethod]
    public void Run_GapOfZeroOverTwoRecords_ExitsTwoWithThePanicsFirstLineAndNoOutput()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--icsv", "--ojson", "gap", "-n", "0", "in.csv");

        Assert.AreEqual((2, string.Empty, "panic: runtime error: integer divide by zero\n"), (exitCode, output, error));
    }

    [TestMethod]
    public void Run_GapOfZeroInPlace_LeavesTheFileAndNoOther()
    {
        FakeMillerSystem system = new();
        int fileCount = system.Files.Files.Count;

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "gap", "-n", "0", "in.csv");

        Assert.AreEqual((2, string.Empty, "panic: runtime error: integer divide by zero\n"), (exitCode, output, error));
        Assert.AreEqual(FakeMillerSystem.InCsv, system.Files.Files["in.csv"]);
        Assert.HasCount(fileCount, system.Files.Files);
    }

    [TestMethod]
    public void Build_VerbStopsWithOutput_WritesItToStandardOutput()
    {
        (int exitCode, string output, string error) = Run(_ => throw new VerbStoppedException("mlr: bad\n") { StandardOutputText = "mlr: said\n" }, "-n", "probe");

        Assert.AreEqual((1, "mlr: said\n", "mlr: bad\n"), (exitCode, output, error));
    }

    /// <summary>mlr reads a verb's file in both of its passes, so a pipe is empty the second time.</summary>
    [TestMethod]
    [DataRow(1, "")]
    [DataRow(2, "")]
    [DataRow(3, "a=1\n")]
    public void Parse_FileOfAFlag_IsOpenedInBothPassesAndEitherMayStopTheRun(int failingOpening, string expectedOutput)
    {
        int openings = 0;
        FakeMillerSystem system = new();
        system.Files.Files["names"] = "text";
        system.PortedVerbs["probe"] = new FamilyVerbAdapter(new VerbEntry("probe", Usage, (_, verbIndex, openFile) =>
        {
            using Stream file = openFile("names");
            Assert.AreEqual('t', file.ReadByte());
            openings++;
            return openings == failingOpening ? VerbParseResult.Failed("mlr probe: EOF") : VerbParseResult.Parsed(verbIndex + 1, _ => new Probe());
        }));

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-n", "probe", "then", "put", "-q", "end{print \"a=1\"}");

        Assert.AreEqual((expectedOutput.Length == 0 ? 1 : 0, expectedOutput, expectedOutput.Length == 0 ? "mlr probe: EOF\n" : string.Empty), (exitCode, output, error));
        Assert.AreEqual(Math.Min(failingOpening, 2), openings);
    }

    [TestMethod]
    public void TransformRecord_FunctionMeetsARegexThatDoesNotParse_StopsWithMillersMessage()
    {
        (int exitCode, string output, string error) = Run(
            surroundings => new Probe((_, _, _) => surroundings.FindFunction("strmatch", 2)(MillerValue.FromString("a"), MillerValue.FromString("("))),
            "--icsv", "probe", "in.csv");

        Assert.AreEqual((1, string.Empty, "mlr: error parsing regexp: missing closing ): `(`\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("--help", 0, Usage, "")]
    [DataRow("-q", 1, "", "mlr probe: option \"-q\" not recognized\n")]
    public void Scan_HelpOrBadFlag_EndsTheRun(string flag, int expectedExitCode, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = Run(_ => new Probe(), "probe", flag);

        Assert.AreEqual((expectedExitCode, expectedOutput, expectedError), (exitCode, output, error));
    }

    [TestMethod]
    public void Build_Surroundings_GiveTheRunsFunctionsAndSettings()
    {
        VerbSurroundings? given = null;
        (int exitCode, _, string error) = Run(
            surroundings =>
            {
                given = surroundings;
                surroundings.StandardError.Write("mlr: warning\n");
                return new Probe();
            },
            "-n", "-O", "--flatsep", ":", "probe");

        Assert.AreEqual((0, "mlr: warning\n"), (exitCode, error));
        Assert.AreEqual(":", given!.FlattenSeparator);
        Assert.AreEqual(8L, given.InferType("010").IntValue);
        Assert.AreEqual("xbc", given.FindFunction("sub", 3)(MillerValue.FromString("abc"), MillerValue.FromString("a"), MillerValue.FromString("x")).OutputText);
        Assert.ThrowsExactly<ArgumentException>(() => given.FindFunction("nosuch", 1));
        Assert.ThrowsExactly<ArgumentException>(() => given.FindFunction("sub", 1));
    }

    [TestMethod]
    public void Build_InferenceWithoutOctalFlag_KeepsALeadingZeroAsText()
    {
        MillerValue value = MillerValue.Absent;

        Run(
            surroundings =>
            {
                value = surroundings.InferType("010");
                return new Probe();
            },
            "-n", "probe");

        Assert.AreEqual(MillerValueKind.String, value.Kind);
    }

    [TestMethod]
    public void RandomDraws_AreTheSequenceTheDslDrawsFrom()
    {
        (_, string fromDsl, _) = Run(_ => new Probe(), "--seed", "1", "-n", "put", "end{print urand(); print urand32(); print urand()}");
        List<string> draws = [];

        Run(
            surroundings =>
            {
                draws.Add(MillerValue.FromFloat(surroundings.RandomDraws.NextFloat64()).OutputText);
                draws.Add(MillerValue.FromInt(surroundings.RandomDraws.NextUInt32()).OutputText);
                return new Probe();
            },
            "--seed", "1", "-n", "probe", "then", "put", "end{print urand()}");

        StringAssert.StartsWith(fromDsl, string.Join('\n', draws) + "\n");
        long int63 = -1;
        Run(
            surroundings =>
            {
                int63 = surroundings.RandomDraws.NextInt63();
                return new Probe();
            },
            "-n", "probe");
        Assert.IsGreaterThanOrEqualTo(0L, int63);
    }

    [TestMethod]
    public void EmitWithContext_NextVerb_SeesThatContextAndLaterRecordsTheirOwn()
    {
        List<(MillerMap Record, RecordContext Context)> held = [];
        (int exitCode, string output, _) = Run(
            _ => new Probe(
                (record, context, sink) =>
                {
                    held.Insert(0, (record, context));
                },
                (_, sink) =>
                {
                    held.ForEach(entry => sink.Emit(entry.Record, entry.Context));
                    MillerMap last = new();
                    last.Put("a", MillerValue.FromString("end"));
                    sink.Emit(last);
                }),
            "--icsv", "--ocsv", "probe", "then", "cat", "then", "put", "-q", "print $a.\":\".NR; end{print NR}", "in.csv");

        Assert.AreEqual((0, "3:2\n1:1\nend:2\n2\n"), (exitCode, output));
    }

    private static void ThrowWhen(bool condition, Exception exception)
    {
        if (condition)
        {
            throw exception;
        }
    }

    private static (int ExitCode, string Output, string Error) Run(Func<VerbSurroundings, IRecordTransformer> construct, params string[] arguments)
    {
        VerbEntry entry = new("probe", Usage, (line, verbIndex) =>
        {
            VerbArgumentCursor cursor = new("probe", line, verbIndex);
            return VerbFlagLoop.Run(cursor, 0, new Dictionary<string, VerbFlagHandler<int>>(), Usage) ?? VerbParseResult.Parsed(cursor.Index, construct);
        });
        FakeMillerSystem system = new();
        system.PortedVerbs["probe"] = new FamilyVerbAdapter(entry);
        return FakeMillerSystem.RunWith(system, string.Empty, arguments);
    }

    private sealed class Probe(Action<MillerMap, RecordContext, IRecordSink>? onRecord = null, Action<RecordContext, IRecordSink>? onEnd = null) : IRecordTransformer
    {
        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink) => onRecord?.Invoke(record, context, sink);

        public void EndOfStream(RecordContext context, IRecordSink sink) => onEnd?.Invoke(context, sink);
    }
}
