namespace Snip.Miller;

[TestClass]
public sealed class MillerRunTests
{
    [TestMethod]
    [DataRow(new[] { "--icsv", "--oyaml", "cat", "in.csv" }, DisplayName = "output")]
    [DataRow(new[] { "--iyaml", "cat", "in.csv" }, DisplayName = "input")]
    [DataRow(new[] { "--icsv", "--ojson", "join", "-i", "yaml", "-j", "a", "-f", "in.csv", "in.csv" }, DisplayName = "join's left file")]
    public void Run_UnportedFormat_AnswersExitTwo(string[] arguments)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, "snip data: the yaml format is not yet ported from Miller.\n"), (exitCode, output, error));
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
}
