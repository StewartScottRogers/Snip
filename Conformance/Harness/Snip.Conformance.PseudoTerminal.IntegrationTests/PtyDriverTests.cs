using System.Diagnostics;
using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>
/// Drives <c>cat</c>, <c>sh</c> and the pinned fzf 0.76.0 under a real pseudo-terminal through <see cref="PtyDriver"/>.
/// Linux only: Inconclusive elsewhere, and for the fzf tests when <c>SNIP_UPSTREAM_FZF</c> is unset.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class PtyDriverTests
{
    private const byte EndOfInput = 0x04;

    private static readonly TerminalSize Size = new(Columns: 40, Rows: 10);

    private static readonly byte[] Candidates = Encoding.ASCII.GetBytes("src/main.rs\nsrc/lib.rs\nREADME.md\n");

    /// <summary>Gets or sets the running test's context.</summary>
    public required TestContext TestContext { get; set; }

    [TestMethod]
    public async Task RunAsync_CatReadsTheTerminal_TypedCharactersAreOnTheFinalFrameAndInStandardOutput()
    {
        RequireDriver();
        PtyScript script = new PtyScript().Type("hello").WaitForText("hello").Type("\n").Send(EndOfInput);

        PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true }
            .RunAsync(Shell("exec cat"), script, TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
        Assert.IsFalse(result.WasKilled);
        Assert.AreEqual(Size, result.FinalFrame.Size);
        Assert.AreEqual("hello", result.FinalFrame.RowText(0).TrimEnd());
        Assert.AreEqual("hello\n", Encoding.UTF8.GetString(result.TerminalOutput.Span));
        Assert.AreEqual("hello\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    public async Task RunAsync_ProgramAsksForTheCursorPosition_AnswersWithRowAndColumn()
    {
        RequireDriver();
        // Reads the six bytes of the answer unechoed, then writes them to standard output without the escape.
        ProcessCommand command = Shell(@"stty -icanon -echo; printf 'a\r\nbc\033[6n' >&2; head -c 6 | tr -d '\033'");

        PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true }
            .RunAsync(command, new PtyScript(), TestContext.CancellationToken);

        Assert.AreEqual("[2;3R", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    public async Task RunAsync_ArgumentsInputEnvironmentAndExitCode_ReachTheProgramAndTheResult()
    {
        RequireDriver();
        ProcessCommand command = new("/bin/sh", ["-c", "cat; printf '%s|%s|' \"$1\" \"$NAME\"; stty size < /dev/tty; exit 7", "sh", "it's $HOME"], Path.GetTempPath())
        {
            StandardInput = Encoding.ASCII.GetBytes("in|"),
            Environment = new Dictionary<string, string?> { ["NAME"] = "value" },
        };

        PtyResult result = await new PtyDriver(Size).RunAsync(command, new PtyScript(), TestContext.CancellationToken);

        Assert.AreEqual(7, result.ExitCode);
        Assert.AreEqual("in|it's $HOME|value|10 40\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    public async Task StartAsync_RunningSession_TakesKeysBetweenWaitsAndGivesTheExitCode()
    {
        RequireDriver();
        PtyDriver driver = new(Size) { StandardInputIsTerminal = true, StandardOutputIsTerminal = true };

        await using PtySession session = await driver.StartAsync(Shell("echo ready; read line; echo got $line; exit 3"), TestContext.CancellationToken);
        await session.WaitForScreenAsync(screen => screen.RowText(0).StartsWith("ready", StringComparison.Ordinal), "ready", TimeSpan.FromSeconds(30), TestContext.CancellationToken);
        session.Send("key\n"u8);

        Assert.IsTrue(await session.WaitForExitAsync(TimeSpan.FromSeconds(30), TestContext.CancellationToken));
        PtyResult result = await session.CollectResultAsync([], wasKilled: false);
        Assert.AreEqual(3, result.ExitCode);
        Assert.Contains("got key", result.FinalFrame.ToString());
    }

    [TestMethod]
    public async Task StartAsync_StandardOutputIsNotTheTerminal_Throws()
    {
        PtyDriver driver = new(Size) { StandardInputIsTerminal = true };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => driver.StartAsync(Shell("true"), TestContext.CancellationToken));
    }

    [TestMethod]
    public async Task RunAsync_ProgramNeverExits_KillsItsProcessGroupWithinTheTimeout()
    {
        RequireDriver();
        // The shell and its child ignore the hangup a closed terminal sends, so only a kill ends them.
        ProcessCommand command = Shell("trap '' HUP INT TERM; sleep 300 & echo $$ $!; echo ready >&2; wait");
        PtyScript script = new PtyScript { ExitTimeout = TimeSpan.FromMilliseconds(200) }.WaitForText("ready");
        long start = Stopwatch.GetTimestamp();

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.IsLessThan(TimeSpan.FromSeconds(5), Stopwatch.GetElapsedTime(start));
        Assert.IsTrue(result.WasKilled);
        Assert.AreEqual(137, result.ExitCode);
        string[] processIds = Encoding.ASCII.GetString(result.StandardOutput.Span).Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries);
        Assert.HasCount(2, processIds);
        foreach (string processId in processIds)
        {
            await AssertStopsRunningAsync(int.Parse(processId, CultureInfo.InvariantCulture));
        }
    }

    [TestMethod]
    public async Task RunAsync_StoppedJobInAGroupOfItsOwn_IsKilledWithTheProgram()
    {
        RequireDriver();
        ProcessCommand command = Shell("set -m; sh -c 'echo $$; kill -STOP $$'; echo stopped >&2; trap '' HUP; read never");
        PtyScript script = new PtyScript { ExitTimeout = TimeSpan.FromMilliseconds(200) }.WaitForText("stopped");

        PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true }.RunAsync(command, script, TestContext.CancellationToken);

        Assert.IsTrue(result.WasKilled);
        await AssertStopsRunningAsync(int.Parse(Encoding.ASCII.GetString(result.StandardOutput.Span), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public async Task RunAsync_StandardOutputIsTheTerminal_WaitsForOutputWrittenTwiceAndForAFile()
    {
        RequireDriver();
        string folder = Directory.CreateTempSubdirectory("snip-pty-file-").FullName;
        try
        {
            string file = Path.Combine(folder, "done");
            ProcessCommand command = new("/bin/sh", ["-c", "test -t 1 && printf aba; read go; : > \"$1\"; read go", "sh", file], folder);
            PtyScript script = new PtyScript().WaitForOutput("a"u8.ToArray(), 2, "a twice").Press("enter").WaitForFile(file).Press("enter");

            PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true, StandardOutputIsTerminal = true }
                .RunAsync(command, script, TestContext.CancellationToken);

            Assert.AreEqual(0, result.ExitCode);
            Assert.IsTrue(result.StandardOutput.IsEmpty);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public async Task RunAsync_TextNeverAppears_FailsWithTheScreen()
    {
        RequireDriver();
        PtyScript script = new PtyScript().WaitForText("shown").WaitForText("absent", TimeSpan.FromMilliseconds(100));

        TimeoutException failure = await Assert.ThrowsExactlyAsync<TimeoutException>(() =>
            new PtyDriver(Size).RunAsync(Shell("echo shown >&2; exec sleep 300"), script, TestContext.CancellationToken));

        Assert.Contains("'absent'", failure.Message);
        Assert.Contains("shown", failure.Message);
    }

    [TestMethod]
    public async Task RunAsync_ProgramExitsBeforeTheText_FailsWithoutWaitingForTheTimeout()
    {
        RequireDriver();
        PtyScript script = new PtyScript().WaitForText("absent", TimeSpan.FromMinutes(5));

        InvalidOperationException failure = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            new PtyDriver(Size).RunAsync(Shell("echo gone >&2"), script, TestContext.CancellationToken));

        Assert.Contains("gone", failure.Message);
    }

    [TestMethod]
    public async Task RunAsync_FzfQueryThenEnter_ExitsZeroWithTheSelectedLine()
    {
        ProcessCommand command = Fzf();
        PtyScript script = new PtyScript().WaitForText("3/3").Type("ma").WaitForText("1/3").Press("enter");

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("src/main.rs\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual("> ma", result.FinalFrame.RowText(9).TrimEnd());
        Assert.StartsWith("  1/3 ", result.FinalFrame.RowText(8));
        Assert.AreEqual("▌ src/main.rs", result.FinalFrame.RowText(7).TrimEnd());
        Assert.AreEqual(new ScreenFrame(Size), result.PrimaryFrame);
    }

    [TestMethod]
    public async Task RunAsync_FzfMultipleSelection_WritesEveryMarkedLine()
    {
        ProcessCommand command = Fzf("--multi");
        // Tab marks the line under the cursor and moves down one.
        PtyScript script = new PtyScript().WaitForText("3/3").Press("up").Press("tab").WaitForText("(1)").Press("tab").WaitForText("(2)").Press("enter");

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("src/lib.rs\nsrc/main.rs\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    [DataRow("enter")]
    [DataRow("esc")]
    [DataRow("tab")]
    [DataRow("btab")]
    [DataRow("space")]
    [DataRow("bspace")]
    [DataRow("del")]
    [DataRow("up")]
    [DataRow("down")]
    [DataRow("right")]
    [DataRow("left")]
    [DataRow("home")]
    [DataRow("end")]
    [DataRow("page-up")]
    [DataRow("page-down")]
    [DataRow("shift-up")]
    [DataRow("shift-down")]
    [DataRow("shift-right")]
    [DataRow("shift-left")]
    [DataRow("ctrl-a")]
    [DataRow("ctrl-z")]
    [DataRow("alt-x")]
    public async Task RunAsync_NamedKey_IsTheKeyFzfBindsByThatName(string keyName)
    {
        ProcessCommand command = Fzf($"--bind={keyName}:print({keyName})+accept");
        PtyScript script = new PtyScript().WaitForText("3/3").Press(keyName);

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual($"{keyName}\nsrc/main.rs\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
    }

    [TestMethod]
    public async Task RunAsync_FzfWithHeight_DrawsInlineOnThePrimaryScreen()
    {
        ProcessCommand command = Fzf("--height=5");
        PtyScript script = new PtyScript().WaitForText("3/3").Press("esc");

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual(130, result.ExitCode);
        Assert.IsTrue(result.StandardOutput.IsEmpty);
        Assert.AreEqual(result.PrimaryFrame, result.FinalFrame);
        Assert.AreEqual(-1, result.TerminalOutput.Span.IndexOf("\u001b[?1049h"u8));
    }

    [TestMethod]
    [DataRow(60, 15)]
    [DataRow(24, 6)]
    public async Task RunAsync_ResizeWhileFzfRuns_FzfRedrawsAtTheNewSize(int columns, int rows)
    {
        ProcessCommand command = Fzf();
        PtyScript script = ResizeAfterFirstScreen(columns, rows).Press("enter");

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual(0, result.ExitCode);
        Assert.AreEqual("src/main.rs\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual(new TerminalSize(columns, rows), result.FinalFrame.Size);
        AssertFzfScreenEndsAtRow(rows - 1, result.FinalFrame);
        Assert.AreEqual(new ScreenFrame(new TerminalSize(columns, rows)), result.PrimaryFrame);
    }

    [TestMethod]
    [DataRow(60, 15)]
    [DataRow(24, 6)]
    public async Task RunAsync_ResizeWhileFzfRunsInline_FzfRedrawsInPlace(int columns, int rows)
    {
        ProcessCommand command = Fzf("--height=5");
        // fzf erases its inline screen when it exits, so the run ends with it still open.
        PtyScript script = ResizeAfterFirstScreen(columns, rows, exitTimeout: TimeSpan.Zero);

        PtyResult result = await new PtyDriver(Size).RunAsync(command, script, TestContext.CancellationToken);

        Assert.IsTrue(result.WasKilled);
        AssertFzfScreenEndsAtRow(4, result.FinalFrame);
        for (int row = 5; row < rows; row++)
        {
            Assert.AreEqual(string.Empty, result.FinalFrame.RowText(row).Trim());
        }
    }

    [TestMethod]
    public async Task RunAsync_ResizeToFewerRows_KeepsTheRowsUpToTheCursor()
    {
        RequireDriver();
        // The shell reads one line after the resize, then reports the size the terminal gives it.
        ProcessCommand command = Shell(@"printf 'one\r\ntwo\r\nthree\r\nfour ready' >&2; read line; stty size");
        PtyScript script = new PtyScript().WaitForText("four ready").Resize(new TerminalSize(Columns: 5, Rows: 3)).Type("\n");

        PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true }
            .RunAsync(command, script, TestContext.CancellationToken);

        Assert.AreEqual("3 5\n", Encoding.UTF8.GetString(result.StandardOutput.Span));
        // The echoed line feed scrolled one more row off the top.
        Assert.AreEqual("three\nfour \n     ", result.FinalFrame.ToString());
    }

    // The separator is drawn to two columns short of the right edge, so a row of this text exists only at the new size.
    private static PtyScript ResizeAfterFirstScreen(int columns, int rows, TimeSpan? exitTimeout = null)
    {
        PtyScript script = exitTimeout is TimeSpan timeout ? new PtyScript { ExitTimeout = timeout } : new PtyScript();
        return script.WaitForText("3/3").Resize(new TerminalSize(columns, rows)).WaitForText(SeparatorRow(columns));
    }

    private static string SeparatorRow(int columns) => $"  3/3 {new string('─', columns - 7)} ";

    private static void AssertFzfScreenEndsAtRow(int promptRow, ScreenFrame frame)
    {
        Assert.AreEqual(">", frame.RowText(promptRow).TrimEnd());
        Assert.AreEqual(SeparatorRow(frame.Size.Columns), frame.RowText(promptRow - 1));
        Assert.AreEqual("▌ src/main.rs", frame.RowText(promptRow - 2).TrimEnd());
        Assert.AreEqual("▌ src/lib.rs", frame.RowText(promptRow - 3).TrimEnd());
        Assert.AreEqual("▌ README.md", frame.RowText(promptRow - 4).TrimEnd());
    }

    private static void RequireDriver()
    {
        if (PtyDriver.FindUnavailableReason() is string reason)
        {
            Assert.Inconclusive(reason);
        }
    }

    private static ProcessCommand Shell(string shellScript) => new("/bin/sh", ["-c", shellScript], Path.GetTempPath());

    private static ProcessCommand Fzf(params string[] arguments)
    {
        RequireDriver();
        string? fzf = UpstreamEnvironment.Find("fzf", Environment.GetEnvironmentVariable);
        if (fzf is null)
        {
            Assert.Inconclusive($"fzf is not installed: set {UpstreamEnvironment.VariableName("fzf")} with Set-DifferentialEnvironment.ps1.");
        }

        return new ProcessCommand(fzf, arguments, Path.GetTempPath()) { StandardInput = Candidates };
    }

    // An orphan stays a zombie (state Z) until init collects it.
    private async Task AssertStopsRunningAsync(int processId)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(5));
        while (IsRunning(processId))
        {
            Assert.IsFalse(limit.IsCancellationRequested, $"Process {processId} still runs.");
            await Task.Delay(10, TestContext.CancellationToken);
        }
    }

    private static bool IsRunning(int processId)
    {
        try
        {
            string status = File.ReadAllText($"/proc/{processId}/stat");
            return status[status.LastIndexOf(')') + 2] is not ('Z' or 'X');
        }
        catch (IOException)
        {
            return false;
        }
    }
}
