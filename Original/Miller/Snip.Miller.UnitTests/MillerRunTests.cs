using Snip.Miller.Formats.FormatCatalogue;

namespace Snip.Miller;

[TestClass]
public sealed class MillerRunTests
{
    private const string BoxTable = "┌───┬───┐\n│ a │ b │\n├───┼───┤\n│ 1 │ 2 │\n├───┼───┤\n│ 3 │ 4 │\n└───┴───┘\n";

    [TestMethod]
    [DataRow(new[] { "--icsv", "--orecutils", "cat", "in.csv" }, DisplayName = "output")]
    [DataRow(new[] { "--irecutils", "cat", "in.csv" }, DisplayName = "input")]
    [DataRow(new[] { "--icsv", "--ojson", "join", "-i", "recutils", "-j", "a", "-f", "in.csv", "in.csv" }, DisplayName = "join's left file")]
    public void Run_UnportedFormat_AnswersExitTwo(string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, "snip data: the recutils format is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--ocsv", "--time", "put", "$c = 1", "in.csv" }, "--icsv --ocsv --time put '$c = 1' in.csv", DisplayName = "a space")]
    [DataRow(new[] { "--time", "-n", "put", "end{}", "a\tb", "x\ny", "it's" }, "--time -n put end{} 'a\tb' x\ny it's", DisplayName = "a tab")]
    [DataRow(new[] { "--time", "-n", "cut", "-f", "" }, "--time -n cut -f ", DisplayName = "an empty argument")]
    public void Run_TimeAfterARunThatSucceeds_WritesTheSecondsAndTheCommandLine(string[] arguments, string commandLine)
    {
        FakeMillerSystem system = new() { Clock = new SteppingClock() };

        (int exitCode, _, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((0, $"1.500000 snip data {commandLine}\n"), (exitCode, error));
    }

    [TestMethod]
    public void Run_TimeWithInPlace_WritesOneLine()
    {
        FakeMillerSystem system = new() { Clock = new SteppingClock() };
        system.Files.Files["two.csv"] = FakeMillerSystem.InCsv;

        (int exitCode, _, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "--time", "cat", "in.csv", "two.csv");

        Assert.AreEqual(0, exitCode);
        Assert.AreEqual(1, error.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length, error);
        Assert.EndsWith(" snip data -I --csv --time cat in.csv two.csv\n", error);
    }

    [TestMethod]
    [DataRow(new[] { "--icsv", "--time", "cat", "nosuch.csv" }, 1, DisplayName = "an input that does not open")]
    [DataRow(new[] { "--icsv", "--time", "put", "$c = asserting_null($a)", "in.csv" }, 1, DisplayName = "a failed verb")]
    [DataRow(new[] { "--time", "-n", "put", "-X", "end{}" }, 0, DisplayName = "no records are run")]
    [DataRow(new[] { "--time", "--version" }, 0, DisplayName = "version")]
    public void Run_TimeWithoutASuccessfulStream_WritesNoLine(string[] arguments, int expectedExitCode)
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual(expectedExitCode, exitCode);
        Assert.DoesNotContain("snip data", error);
    }

    /// <summary>Measured: the records count over all inputs, also those <c>head</c> ignores, each before the first verb takes it.</summary>
    [TestMethod]
    [DataRow("1", "NR=1 FNR=1 FILENAME=in.csv\nNR=2 FNR=2 FILENAME=in.csv\nNR=3 FNR=1 FILENAME=in.csv\nNR=4 FNR=2 FILENAME=in.csv\n")]
    [DataRow("2", "NR=2 FNR=2 FILENAME=in.csv\nNR=4 FNR=2 FILENAME=in.csv\n")]
    public void Run_NrProgressMod_WritesALineForEveryNthRecordRead(string every, string expected)
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run("--icsv", "--nr-progress-mod", every, "head", "-n", "1", "in.csv", "in.csv");

        Assert.AreEqual((0, expected), (exitCode, error));
    }

    [TestMethod]
    [DataRow(new[] { "--nr-progress-mod", "1", "seqgen", "--stop", "3", "in.csv" }, DisplayName = "seqgen")]
    [DataRow(new[] { "--nr-progress-mod", "1", "-n", "put", "end{}" }, DisplayName = "no input")]
    public void Run_NrProgressModWithoutRecordsRead_WritesNothing(string[] arguments)
    {
        (int exitCode, _, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((0, string.Empty), (exitCode, error));
    }

    /// <summary>mlr reads these files only in <c>repl</c> and <c>script</c>: a verb chain neither reads them nor runs what they hold.</summary>
    [TestMethod]
    [DataRow(new[] { "--load", "evil.mlr" }, DisplayName = "--load")]
    [DataRow(new[] { "--mload", "evil.mlr", "nosuch.mlr", "--" }, DisplayName = "--mload")]
    [DataRow(new[] { "--no-auto-unsparsify" }, DisplayName = "--no-auto-unsparsify")]
    public void Run_FlagThatDoesNothing_PrintsTheRecordsAndStartsNothing(string[] flag)
    {
        FakeMillerSystem system = new();
        system.Files.Files["evil.mlr"] = "end { system(\"echo\"); tee > \"written\", $* }";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, [.. flag, "--icsv", "--ocsv", "cat", "in.csv"]);

        Assert.AreEqual((0, FakeMillerSystem.InCsv, string.Empty), (exitCode, output, error));
        Assert.IsEmpty(system.StartedPrograms);
        Assert.IsFalse(system.Files.Files.ContainsKey("written"));
    }

    /// <summary>A clock that reads zero the first time, when the run starts, and 1.5 seconds ever after.</summary>
    private sealed class SteppingClock : TimeProvider
    {
        private bool wasRead;

        public override long TimestampFrequency => 2;

        public override long GetTimestamp()
        {
            long now = this.wasRead ? 3 : 0;
            this.wasRead = true;
            return now;
        }
    }

    [TestMethod]
    public void Run_EveryUnportedInputFormat_AnswersExitTwo()
    {
        foreach (string formatName in RecordReaderCatalogue.NotYetPortedFormatNames)
        {
            AssertAnswersNotYetPorted(formatName, "-i", formatName, "cat", "in.csv");
        }
    }

    [TestMethod]
    public void Run_EveryUnportedOutputFormat_AnswersExitTwo()
    {
        foreach (string formatName in RecordWriterCatalogue.NotYetPortedFormatNames)
        {
            AssertAnswersNotYetPorted(formatName, "--icsv", "-o", formatName, "cat", "in.csv");
        }
    }

    /// <summary>Measured: <c>unflatten</c> and the auto-unflatten after it both meet the name, and mlr warns once.</summary>
    [TestMethod]
    public void Run_UnflattenBeforeAutoUnflatten_WarnsOnceAboutAName()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--ojson", "seqgen", "--stop", "1", "-f", "g..h", "then", "unflatten");

        Assert.AreEqual((0, "[\n{\n  \"g..h\": 1\n}\n]\n"), (exitCode, output));
        Assert.AreEqual("mlr: field name \"g..h\" contains separator \".\" but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.\n", error);
    }

    /// <summary>mlr unflattens CSV input's records for JSON output unless the last verb is <c>flatten</c> (measured).</summary>
    [TestMethod]
    [DataRow(new[] { "flatten" }, "{\"a.b\": 1}\n", DisplayName = "last")]
    [DataRow(new[] { "cat", "then", "flatten", "-f", "zz" }, "{\"a.b\": 1}\n", DisplayName = "last of two")]
    [DataRow(new[] { "flatten", "then", "cat" }, "{\"a\": {\"b\": 1}}\n", DisplayName = "not last")]
    public void Run_FlattenInTheChain_StopsUnflatteningOnlyWhenLast(string[] verbs, string expected)
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run(["--icsv", "--ojsonl", "seqgen", "--stop", "1", "-f", "a.b", "then", .. verbs]);

        Assert.AreEqual((0, expected), (exitCode, output));
    }

    [TestMethod]
    public void Run_Reshape_GivesMillersRecords()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojson", "reshape", "-s", "a,b", "in.csv");

        Assert.AreEqual((0, "[\n{\n  \"1\": 2,\n  \"3\": 4\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_Stats1_GivesMillersRecords()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojson", "stats1", "-a", "sum", "-f", "b", "in.csv");

        Assert.AreEqual((0, "[\n{\n  \"b_sum\": 6\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_TimeZoneFlag_SetsTzInTheEnvironment()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "-n", "--tz", "UTC", "put", "end{print ENV[\"TZ\"]}");

        Assert.AreEqual((0, "UTC\n"), (exitCode, output));
        Assert.AreEqual("UTC", system.Variables["TZ"]);
    }

    [TestMethod]
    public void Run_Seed_MakesRandomNumbersRepeat()
    {
        (_, string first, _) = FakeMillerSystem.Run("-n", "--seed", "7", "put", "end{print urandint(1,1000000)}");
        (_, string second, _) = FakeMillerSystem.Run("-n", "--seed", "7", "put", "end{print urandint(1,1000000)}");

        Assert.AreEqual(first, second);
    }

    [TestMethod]
    public void Run_FmtnumUnhandledFormat_PrintsItsLineAheadOfTheRecords()
    {
        (int exitCode, string output, _) = FakeMillerSystem.Run("--icsv", "--ojsonl", "head", "-n", "1", "then", "put", "print \"p\"; $b=fmtnum($a,\"abc\")", "in.csv");

        Assert.AreEqual((0, "mlr: unhandled format string \"abc\": no leading \"%\"\np\n{\"a\": 1, \"b\": (error)}\n"), (exitCode, output));
    }

    [TestMethod]
    public void Run_EmptyFileName_GivesTheOperatingSystemsText()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(new FakeMillerSystem(), string.Empty, "--from", "", "cat");

        Assert.AreEqual((1, string.Empty, "mlr: open : The system cannot find the file specified.\n"), (exitCode, output, error));
    }

    /// <summary>Measured with mlr 6.24.0.</summary>
    [TestMethod]
    [DataRow(new[] { "--icsv", "--obox", "cat", "in.csv" }, BoxTable, DisplayName = "--obox")]
    [DataRow(new[] { "--c2u", "cat", "in.csv" }, BoxTable, DisplayName = "--c2u")]
    [DataRow(new[] { "--box", "cat", "in.box" }, BoxTable, DisplayName = "--box")]
    [DataRow(new[] { "--ibox", "--ojson", "cat", "in.box" }, "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n", DisplayName = "--ibox")]
    [DataRow(new[] { "--icsv", "--ojsonl", "join", "-i", "box", "-j", "a", "-f", "in.box", "in.csv" }, "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", DisplayName = "join's left file")]
    public void Run_BoxFormat_GivesMillersOutput(string[] arguments, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["in.box"] = BoxTable;

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    /// <summary>Measured with mlr 6.24.0: the reader is refused before any input is opened, and only PPRINT input reads the fixed-width flags.</summary>
    [TestMethod]
    [DataRow("--ipprint", 1, "", "mlr: --fixed or --fw not allowed with barred input\n", DisplayName = "PPRINT")]
    [DataRow("--icsv", 0, "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", "", DisplayName = "CSV ignores both")]
    public void Run_FixedWidthWithBarredInput_GivesMillersAnswer(string format, int expectedExit, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(format, "--fw", "--barred-input", "--ojsonl", "cat", "in.csv");

        Assert.AreEqual((expectedExit, expectedOutput, expectedError), (exitCode, output, error));
    }

    private static void AssertAnswersNotYetPorted(string formatName, params string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: the {formatName} format is not yet ported from Miller.\n"), (exitCode, output, error));
    }
}
