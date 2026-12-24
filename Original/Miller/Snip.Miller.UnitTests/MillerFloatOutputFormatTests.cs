using Snip.Command.Abstractions;

namespace Snip.Miller;

/// <summary>
/// <c>--ofmt</c> and <c>MLR_OFMT</c> through <c>snip data</c>: which one counts, and that a format stays within its run however runs
/// overlap or end. Expected texts are measured with the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class MillerFloatOutputFormatTests
{
    private const string Records = "a=1,b=0.1234567\n";

    [TestMethod]
    [DataRow(null, "a=1,b=0.1234567\n")]
    [DataRow("", "a=1,b=0.1234567\n")]
    [DataRow("%.2f", "a=1,b=0.12\n")]
    public void Run_MlrOfmt_FormatsFloats(string? variable, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), Run(variable, Records, "cat"));

    [TestMethod]
    [DataRow(new[] { "--ofmt", "%.3f" }, "a=1,b=0.123\n")]
    [DataRow(new[] { "--ofmte", "3" }, "a=1,b=1.235e-01\n")]
    [DataRow(new[] { "--ofmtf", "4" }, "a=1,b=0.1235\n")]
    [DataRow(new[] { "--ofmtg", "2" }, "a=1,b=0.12\n")]
    [DataRow(new[] { "--ofmt", "" }, "a=1,b=0.1234567\n")]
    [DataRow(new[] { "--ofmt", "%.3f", "-S" }, "a=1,b=0.1234567\n")]
    public void Run_Ofmt_WinsOverMlrOfmt(string[] flags, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), Run("%.1f", Records, [.. flags, "cat"]));

    [TestMethod]
    [DataRow("cat")]
    [DataRow("put", "$x=")]
    [DataRow("version")]
    public void Run_UnusableFormat_EndsTheRunBeforeAnythingElseAndSaysSoTwice(params string[] arguments)
    {
        const string Message = "mlr: unhandled format string \"abc\": no leading \"%\"\n";

        Assert.AreEqual((1, Message, Message), Run(null, Records, ["--ofmt", "abc", .. arguments]));
    }

    [TestMethod]
    [DataRow("--ojson", "[\n{\n  \"a\": 1,\n  \"b\": 0.1234567\n}\n]\n")]
    [DataRow("--ojsonl", "{\"a\": 1, \"b\": 0.1234567}\n")]
    [DataRow("--ocsv", "a,b\n1,  0.12\n")]
    public void Run_TextThatIsNotAJsonNumber_IsNotWrittenToJson(string format, string expected) =>
        Assert.AreEqual((0, expected, string.Empty), Run("%6.2f", Records, format, "cat"));

    /// <summary>The second reads its input only once the first has a format, and the first goes on only once the second has formatted.</summary>
    [TestMethod]
    public async Task Run_TwoAtTheSameTime_KeepTheirOwnFormats()
    {
        using Barrier bothRunning = new(2);
        Task<string> first = Task.Factory.StartNew(() => RunFrom(new MeetingReader(bothRunning), "--ofmt", "%.2f", "cat"), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task<string> second = Task.Factory.StartNew(() => RunFrom(new MeetingReader(bothRunning), "--ofmt", "%.4f", "cat"), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        Assert.AreEqual("a=1,b=0.12\n", await first);
        Assert.AreEqual("a=1,b=0.1235\n", await second);
        Assert.AreEqual((0, Records, string.Empty), Run(null, Records, "cat"));
    }

    [TestMethod]
    public void Run_AfterARunWithAFormat_FormatsNothing()
    {
        Assert.AreEqual((0, "a=1,b=0.1\n", string.Empty), Run(null, Records, "--ofmt", "%.1f", "cat"));
        Assert.AreEqual((0, Records, string.Empty), Run(null, Records, "cat"));
    }

    [TestMethod]
    public void Run_AfterARunThatThrew_FormatsNothing()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => RunFrom(new ThrowingReader(), "--ofmt", "%.1f", "cat"));

        Assert.AreEqual((0, Records, string.Empty), Run(null, Records, "cat"));
    }

    /// <summary>A chain this long goes on on a thread of its own when the stack is nearly full (ADR-0277).</summary>
    [TestMethod]
    public void Run_ChainThatNeedsAFreshStack_FormatsOnItsThreadToo()
    {
        string[] chain = [.. Enumerable.Repeat(new[] { "cat", "then" }, 12_000).SelectMany(verb => verb), "put", "$c=$b.\"\""];

        Assert.AreEqual((0, "a=1,b=0.12,c=0.12\n", string.Empty), Run("%.2f", Records, chain));
    }

    /// <summary>mlr sets its global format once a file and never takes it away, so an empty <c>MLR_OFMT</c> leaves the last one (measured).</summary>
    [TestMethod]
    public void Run_InPlaceWithAProgramThatChangesMlrOfmt_FormatsTheLaterFiles()
    {
        FakeMillerSystem system = new();
        foreach (string name in new[] { "1", "2", "3", "4" })
        {
            system.Files.Files[name] = "b=0.1234567\n";
        }

        const string Program = "ENV[\"MLR_OFMT\"] = FILENAME == \"1\" ? \"%.2f\" : \"\"";
        (int, string, string) result = FakeMillerSystem.RunWith(system, string.Empty, "-I", "put", Program, "1", "2", "3", "4");

        Assert.AreEqual((0, string.Empty, string.Empty), result);
        Assert.AreEqual("b=0.1234567\n|b=0.12\n|b=0.12\n|b=0.12\n", string.Join('|', new[] { "1", "2", "3", "4" }.Select(name => system.Files.Files[name])));
    }

    [TestMethod]
    public void Run_InPlaceWithAnUnusableFormat_KeepsTheFile()
    {
        FakeMillerSystem system = new();

        (int exitCode, _, _) = FakeMillerSystem.RunWith(system, string.Empty, "-I", "--ofmt", "%.5000f", "--csv", "cat", "in.csv");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual(FakeMillerSystem.InCsv, system.Files.Files["in.csv"]);
    }

    private static (int ExitCode, string Output, string Error) Run(string? variable, string standardInput, params string[] arguments)
    {
        FakeMillerSystem system = new();
        if (variable is not null)
        {
            system.Variables["MLR_OFMT"] = variable;
        }

        return FakeMillerSystem.RunWith(system, standardInput, arguments);
    }

    private static string RunFrom(TextReader standardInput, params string[] arguments)
    {
        using StringWriter output = new();
        new MillerCommand(new FakeMillerSystem().System).Run(new SnipInvocation(arguments, standardInput, output, TextWriter.Null, CancellationToken.None));
        return output.ToString();
    }

    /// <summary>Gives the records only when the other run reads too, by when both have their formats.</summary>
    private sealed class MeetingReader(Barrier bothRunning) : StringReader(Records)
    {
        private bool hasMet;

        public override int Read(char[] buffer, int index, int count)
        {
            if (!this.hasMet)
            {
                this.hasMet = true;
                Assert.IsTrue(bothRunning.SignalAndWait(TimeSpan.FromMinutes(1)));
            }

            return base.Read(buffer, index, count);
        }
    }

    private sealed class ThrowingReader() : StringReader(Records)
    {
        public override int Read(char[] buffer, int index, int count) => throw new InvalidOperationException("read");
    }
}
