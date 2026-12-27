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
