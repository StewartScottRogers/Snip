using System.Diagnostics;
using System.Text;
using Snip.Command.Abstractions;
using Snip.Miller;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares with the pinned mlr 6.24.0 what happens when a command that records or text are piped to ends, or closes its input, before it
/// has read everything, and what <c>system</c> and <c>exec</c> give (ADR-0359). mlr gives each of these answers in 20 runs of 20.
/// </summary>
/// <remarks>
/// mlr ends quietly while the pipe has room for what the command left: 4,096 bytes on Windows, 65,536 on Linux. Past that it hangs for two
/// minutes before it fails, so there snip is run alone and its answer compared with the one mlr was measured to give at last.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerPipedCommandDifferentialTests
{
    /// <summary>Inside MSYS2, mlr runs commands through <c>sh</c>; the tests choose <c>cmd.exe</c> on Windows.</summary>
    private static readonly Dictionary<string, string?> PlatformShell = new() { ["MSYSTEM"] = null };

    private static readonly string Gone = OperatingSystem.IsWindows() ? "write |1: The pipe is being closed." : "write |1: broken pipe";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("print | \"{0}\", $i")]
    [DataRow("printn | \"{0}\", $i")]
    [DataRow("dump | \"{0}\", $*")]
    [DataRow("tee | \"{0}\", $*")]
    [DataRow("emit | \"{0}\", $*")]
    [DataRow("emitp | \"{0}\", $*")]
    [DataRow("@c = $i; emitf | \"{0}\", @c")]
    public async Task Run_CommandReadsNothing_EndsAsMlr(string statement)
    {
        foreach (string command in new[] { "exit 0", "exit 3", "echo x", "nosuchcmd" })
        {
            await this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", "200", "then", "put", "-q", statement.Replace("{0}", command, StringComparison.Ordinal)]);
        }
    }

    [TestMethod]
    [DataRow("exit 0")]
    [DataRow("exit 3")]
    [DataRow("nosuchcmd")]
    public async Task Run_TeesCommandReadsNothing_EndsAsMlr(string command)
    {
        await this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", "200", "then", "tee", "-p", command, "then", "put", "-q", "end{print NR}"]);
        await this.AssertMatchesAsync(["--ojson", "--ofmt", "%.3f", "seqgen", "--start", "1", "--stop", "2", "then", "put", "$x = 3.123456", "then", "tee", "-p", command]);
        await this.AssertMatchesAsync(["-n", "tee", "-p", command]);
    }

    /// <summary>The other command and the file get everything. <c>sort</c> writes only once its input has ended.</summary>
    [TestMethod]
    public async Task Run_OneOfSeveralCommandsReadsNothing_TheOthersGetEverythingAsMlr()
    {
        ProcessResult result = await this.AssertMatchesAsync(
            ["seqgen", "--start", "1", "--stop", "200", "then", "put", "-q", "print | \"exit 0\", $i; print | \"sort\", $i; tee > \"f\", $*"]);

        Assert.HasCount(200, Encoding.UTF8.GetString(result.StandardOutput.Span).Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [TestMethod]
    [DataRow("put", "-q", "tee | \"exit 0\", $*; emit mapsum($*, {\"b\": 1})")]
    [DataRow("put", "print | \"nosuchcmd\", $a")]
    [DataRow("tee", "-p", "exit 0", "then", "put", "$b = 1")]
    public async Task Run_InPlace_RewritesTheFileAsMlr(params string[] chain) => await this.AssertMatchesAsync(["-I", .. chain, "p"]);

    [TestMethod]
    public async Task Run_TextThatIsNotAscii_ReachesTheCommandAsMlrs() =>
        await this.AssertMatchesAsync(["-n", "put", "end{print | \"sort\", \"h\u00E9 \u65E5\u672C\"}"]);

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("print | \"head -n 1\", $i")]
    [DataRow("tee | \"head -n 1\", $*")]
    [DataRow("print | \"exec <&-; sleep 1; echo late\", $i")]
    [DataRow("print | \"yes | head -n 1\", $i")]
    [DataRow("print | \"kill -9 $$\", $i")]
    public async Task Run_CommandReadsLittle_EndsAsMlr(string statement) =>
        await this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", "200", "then", "put", "-q", statement]);

    /// <summary>The largest text that stays quiet: the pipe's whole room.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    public async Task Run_CommandReadsNothingAndThePipeIsJustFull_EndsAsMlr()
    {
        int room = OperatingSystem.IsWindows() ? 4096 : 65_536;
        ProcessResult result = await this.AssertMatchesAsync(["-n", "put", $"end{{printn | \"exit 0\", leftpad(\"x\", {room}, \"x\")}}"]);

        Assert.AreEqual(0, result.ExitCode);
    }

    /// <summary>What mlr says after two minutes, in 20 runs of 20 on Linux and 5 of 5 on Windows.</summary>
    [TestMethod]
    [DataRow("", "put", "-q", "print | \"exit 0\", $i")]
    [DataRow("", "put", "-q", "dump | \"exit 0\", $*")]
    [DataRow("error on end-of-stream close: ", "put", "-q", "tee | \"exit 0\", $*")]
    [DataRow("error on end-of-stream close: ", "put", "-q", "emit | \"exit 0\", $*")]
    [DataRow("error closing tee \"| exit 0\":\n", "tee", "-p", "exit 0", "then", "put", "-q", "end{print NR}")]
    public async Task Run_CommandReadsNothingOf100000Records_FailsAsMlrDoesAtLast(string context, params string[] chain)
    {
        await RunSnipInFolderAsync(async (_, start) =>
        {
            (int exitCode, string output, string error) = await this.RunAsync(start, ["data", "seqgen", "--start", "1", "--stop", "100000", "then", .. chain]);

            Assert.AreEqual((1, chain[0] == "tee" ? "100000\n" : string.Empty, $"mlr: {context}{Gone}\n"), (exitCode, output, error));
        });
    }

    /// <summary>
    /// Compares the same runs with mlr itself, all at once: each waits two idle minutes in mlr. The rows above then tell in seconds what broke.
    /// </summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
    public async Task Run_CommandsReadNothingOf100000Records_EndAsMlrs()
    {
        string[][] chains =
        [
            ["put", "-q", "print | \"exit 0\", $i"],
            ["put", "-q", "tee | \"exit 0\", $*"],
            ["put", "-q", "emit | \"exit 0\", $*"],
            ["tee", "-p", "exit 0", "then", "put", "-q", "end{print NR}"],
        ];

        ProcessResult[] results = await Task.WhenAll(chains.Select(chain =>
            this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", "100000", "then", .. chain])));

        Assert.IsTrue(results.All(result => result.ExitCode == 1));
    }

    /// <summary>The failure leaves the file of <c>-I</c> as it was and nothing beside it, and the other file and command have everything.</summary>
    [TestMethod]
    public async Task Run_CommandReadsNothingOf100000Records_LosesNothingElse()
    {
        await RunSnipInFolderAsync(async (folder, start) =>
        {
            string records = string.Concat(Enumerable.Range(1, 100_000).Select(number => $"a={number}\n"));
            string path = Path.Combine(folder, "p");
            await File.WriteAllTextAsync(path, records, this.TestContext.CancellationToken);

            (int exitCode, string output, string error) = await this.RunAsync(
                start, ["data", "-I", "put", "-q", "tee | \"exit 0\", $*; tee > \"f\", $*; print | \"sort\", $a; emit {\"b\": 1}", "p"]);

            Assert.AreEqual((1, $"mlr: error on end-of-stream close: {Gone}\n"), (exitCode, error));
            Assert.AreEqual(records, await File.ReadAllTextAsync(path, this.TestContext.CancellationToken));
            Assert.AreEqual(records, await File.ReadAllTextAsync(Path.Combine(folder, "f"), this.TestContext.CancellationToken));
            Assert.HasCount(100_000, output.Split('\n', StringSplitOptions.RemoveEmptyEntries));
            Assert.AreSequenceEqual(["f", "p"], Directory.GetFileSystemEntries(folder).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        });
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("system(\"yes | head -n 1\")")]
    [DataRow("exec(\"sh\", [\"-c\", \"yes | head -n 1\"])")]
    [DataRow("exec(\"sh\", [\"-c\", \"pwd; yes | head -n 1\"], {\"dir\": \"/\"})")]
    [DataRow("exec(\"pwd\", [], {\"dir\": \"/nosuch\"})")]
    [DataRow("exec(\"sh\", [\"-c\", \"echo $0 $X; cat\"], {\"env\": [\"X=1\", \"PATH=/usr/bin:/bin\"], \"stdin_string\": \"in\"})")]
    [DataRow("exec(\"sh\", [\"-c\", \"echo a; echo b >&2; echo c\"], {\"combined_output\": true})")]
    [DataRow("exec(\"sh\", [\"-c\", \"echo a\"], {\"stdin_string\": leftpad(\"x\", 200000, \"x\")})")]
    [DataRow("system(\"cat; echo y\")")]
    [DataRow("system(\"kill -PIPE $$; echo alive\")")]
    [DataRow("exec(\"/nosuch/program\")")]
    public async Task Run_SystemAndExec_GiveWhatMlrsDo(string call) => await this.AssertMatchesAsync(["-n", "put", $"end{{print {call}}}"]);

    /// <summary>What a command writes to standard error is dropped, and one that fails gives an error, on every platform.</summary>
    [TestMethod]
    [DataRow("system(\"echo a& echo b 1>&2\")")]
    [DataRow("system(\"echo a& exit 3\")")]
    [DataRow("system(\"exit 0\")")]
    [DataRow("system(\"sort\")")]
    [DataRow("system(\"nosuchcmd\")")]
    [DataRow("exec(\"sort\", [], {\"stdin_string\": \"b\\na\\n\"})")]
    public async Task Run_CommandThatFailsOrComplains_GivesWhatMlrsDoes(string call) => await this.AssertMatchesAsync(["-n", "put", $"end{{print {call}}}"]);

    /// <summary>A full disk is an error whatever became of a command.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("print > \"/dev/full\", $i")]
    [DataRow("dump > \"/dev/full\", $*")]
    [DataRow("tee > \"/dev/full\", $*")]
    [DataRow("emit > \"/dev/full\", $*")]
    [DataRow("print | \"exit 0\", $i; print > \"/dev/full\", $i")]
    public async Task Run_DiskIsFull_FailsAsMlr(string statement)
    {
        foreach (string records in new[] { "2", "10000" })
        {
            ProcessResult result = await this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", records, "then", "put", "-q", statement]);
            Assert.AreEqual(1, result.ExitCode);
        }

        await this.AssertMatchesAsync(["seqgen", "--start", "1", "--stop", "2", "then", "tee", "/dev/full"]);
        await this.AssertMatchesAsync(["-I", "put", "print > \"/dev/full\", 1", "p"]);
    }

    /// <summary>
    /// A caller of the .NET API keeps its own handling of <c>SIGPIPE</c>, and once a run is over, failed or not, none of its commands is left,
    /// running or as a zombie. Each command writes down its process number, since other tests have children at the same time.
    /// </summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("print | \"echo $$ >> {0}; exit 0\", 1; print system(\"echo $$ >> {0}; yes | head -n 1\")", 2)]
    [DataRow("print | \"echo $$ >> {0}; cat >/dev/null; sleep 1\", 1; @x = asserting_null(1)", 1)]
    public void Run_InTheCallersProcess_LeavesNoCommandAndNoSignalSettingBehind(string statements, int commands)
    {
        string numbers = Path.GetTempFileName();
        try
        {
            string before = IgnoredSignals();
            string program = $"end{{{statements.Replace("{0}", numbers, StringComparison.Ordinal)}}}";

            new MillerCommand().Run(new SnipInvocation(["-n", "put", program], TextReader.Null, TextWriter.Null, TextWriter.Null, this.TestContext.CancellationToken));

            string[] started = File.ReadAllLines(numbers);
            Assert.HasCount(commands, started);
            Assert.IsEmpty(started.Where(number => Directory.Exists($"/proc/{number}")));
            Assert.AreEqual(before, IgnoredSignals());
        }
        finally
        {
            File.Delete(numbers);
        }
    }

    [TestMethod]
    public void Run_IsCancelled_StopsTheCommandThatRunsOn()
    {
        string sleep = OperatingSystem.IsWindows() ? "ping -n 60 127.0.0.1 >nul" : "sleep 60";
        using StringWriter error = new();
        Stopwatch elapsed = Stopwatch.StartNew();

        int exitCode = new MillerCommand().Run(new SnipInvocation(
            ["-n", "put", $"end{{print | \"{sleep}\", 1; @x = asserting_null(1)}}"], TextReader.Null, TextWriter.Null, error, new CancellationToken(canceled: true)));

        // The assertion comes after the command has started.
        Assert.AreEqual(1, exitCode);
        Assert.Contains("is_null type-assertion failed", error.ToString());
        Assert.IsGreaterThan(TimeSpan.FromMilliseconds(400), elapsed.Elapsed);
        Assert.IsLessThan(TimeSpan.FromSeconds(45), elapsed.Elapsed);
    }

    private static string IgnoredSignals() => File.ReadAllLines("/proc/self/status").Single(line => line.StartsWith("SigIgn", StringComparison.Ordinal));

    private static async Task RunSnipInFolderAsync(Func<string, ProcessStartInfo, Task> run)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-piped-");
        try
        {
            ProcessStartInfo start = new(Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip"))
            {
                WorkingDirectory = folder.FullName,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.Environment["MLRRC"] = "__none__";
            start.Environment.Remove("MSYSTEM");
            start.Environment.Remove("MLR_NO_SHELL");
            await run(folder.FullName, start);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(ProcessStartInfo start, string[] arguments)
    {
        foreach (string argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        try
        {
            process.StandardInput.Close();
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(this.TestContext.CancellationToken);
            limit.CancelAfter(TimeSpan.FromSeconds(90));
            Task<string> output = process.StandardOutput.ReadToEndAsync(limit.Token);
            Task<string> error = process.StandardError.ReadToEndAsync(limit.Token);
            await process.WaitForExitAsync(limit.Token);
            return (process.ExitCode, await output, await error);
        }
        catch
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
    }

    private async Task<ProcessResult> AssertMatchesAsync(string[] arguments) =>
        (await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(
            this.TestContext, new FixtureTreeBuilder().AddFile("p", "a=1\na=2\n"), PlatformShell, string.Empty, arguments)).Result;
}
