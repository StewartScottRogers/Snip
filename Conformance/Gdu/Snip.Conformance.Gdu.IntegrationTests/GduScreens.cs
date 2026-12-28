using System.Collections.Frozen;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// The pinned gdu 6.0.0 and <c>snip disk</c> running side by side in pseudo-terminals of their own on one temporary tree, given the
/// same keys (ADR-0310). After each key it waits until both show what the test names and their screens are the same.
/// The pseudo-terminals are Windows pseudo-consoles or, on Linux, util-linux's <c>script</c>.
/// </summary>
/// <remarks>
/// gdu's UI deletes files and starts programs, so only the keys of <see cref="HarmlessKeys"/> are sent, besides those
/// <see cref="PressInArchiveAsync"/> and <see cref="RunShellAsync"/> make safe; the tree is a
/// temporary directory this makes and deletes, and the config file and home directory of both are in it.
/// </remarks>
internal sealed class GduScreens : IAsyncDisposable
{
    /// <summary>The size of a default terminal.</summary>
    public static readonly TerminalSize StandardSize = new(Columns: 80, Rows: 24);

    // The first screen of a program just built can take a minute, while the virus scanner reads it.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(3);
    private static readonly TimeSpan KeyTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan CompareInterval = TimeSpan.FromMilliseconds(25);

    private const int PathRow = 1;
    private const string PathEnd = " ---";

    private const string ConfigFile = "gdu.yaml";
    private const string HomeDirectory = "home";
    private const string GduShellRecord = "gdu-shell";
    private const string SnipShellRecord = "snip-shell";

    /// <summary>The keys that only look: never add one that deletes, writes, copies or starts a program (d, e, D, E, y, v, o, b, Ctrl+Z).</summary>
    private static readonly FrozenSet<string> HarmlessKeys = new[]
    {
        "up", "down", "left", "right", "home", "end", "page-up", "page-down", "enter", "esc", "ctrl-c",
        "h", "j", "k", "l", "g", "G", "space", "a", "B", "c", "m", "n", "s", "C", "M", "I", "i", "x", "r", "/", "T", "?", "q", "Q",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>The keys gdu refuses in an archive before anything else, for <see cref="PressInArchiveAsync"/> alone.</summary>
    private static readonly FrozenSet<string> KeysRefusedInArchives = new[] { "d", "e", "b", "v" }.ToFrozenSet(StringComparer.Ordinal);

    // Nothing of the developer's reaches either program: no config file, home or colour setting.
    private static readonly string[] HomeVariables = ["HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "XDG_CONFIG_HOME"];

    private static readonly string[] RemovedVariables =
        ["COLORTERM", "NO_COLOR", "TCELL_TRUECOLOR", "TCELL_ALTSCREEN", "COLUMNS", "LINES", "BLOCK_SIZE", "BLOCKSIZE", "GDU_ALLOW_DELETE_WITH_FILTER"];

    private readonly DirectoryInfo temporary;

    // Set by StartProgramsAsync, before anyone else has this.
    private PtySession gdu = null!;
    private PtySession snip = null!;
    private readonly CancellationToken cancellation;
    private readonly bool areKeysTurnedOff;
    private readonly bool hasStandInShell;
    private string[] expectedTree;

    private GduScreens(DirectoryInfo temporary, GduScreenCase screenCase, CancellationToken cancellation)
    {
        this.temporary = temporary;
        this.cancellation = cancellation;
        areKeysTurnedOff = screenCase.Configuration == GduScreenCase.KeysTurnedOff;
        hasStandInShell = screenCase.HasStandInShell;
        expectedTree = ListTree();
    }

    /// <summary>Gets the absolute path of the tree, in whose root both programs run.</summary>
    public string TreePath => Path.Combine(temporary.FullName, "tree");

    /// <summary>Starts both programs, or ends the test Inconclusive where gdu is not installed.</summary>
    /// <param name="screenCase">What both run on.</param>
    /// <param name="cancellation">Ends the waits.</param>
    /// <returns>Both running; disposing this ends them and deletes the tree.</returns>
    public static async Task<GduScreens> StartAsync(GduScreenCase screenCase, CancellationToken cancellation)
    {
        if (!OperatingSystem.IsWindows() && PtyDriver.FindUnavailableReason() is string reason)
        {
            Assert.Inconclusive(reason);
        }

        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-gdu-screens-");
        try
        {
            // On NTFS new files take their folder's compression, and the space a compressed file occupies changes until the disk has written it.
            if (OperatingSystem.IsWindows())
            {
                await new ChildProcessRunner().RunAsync(new ProcessCommand(Path.Combine(Environment.SystemDirectory, "compact.exe"), ["/u", temporary.FullName], temporary.FullName), cancellation);
            }

            screenCase.Tree.WriteTo(Path.Combine(temporary.FullName, "tree"));
            if (screenCase.ExportOfTree is string export)
            {
                WriteExportOfTree(Path.Combine(temporary.FullName, "tree"), export);
            }

            Directory.CreateDirectory(Path.Combine(temporary.FullName, HomeDirectory));
            File.WriteAllText(Path.Combine(temporary.FullName, ConfigFile), screenCase.Configuration);
            GduScreens screens = new(temporary, screenCase, cancellation);
            await screens.StartProgramsAsync(gdu, screenCase);
            return screens;
        }
        catch
        {
            temporary.Delete(recursive: true);
            throw;
        }
    }

    // Sets both sessions, or neither: a gdu already running is ended when snip does not start.
    private async Task StartProgramsAsync(string gduPath, GduScreenCase screenCase)
    {
        string snipPath = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");
        PtySession upstream = await StartProgramAsync(CommandFor(gduPath, [], screenCase.Arguments, GduShellRecord), screenCase.Size);
        try
        {
            snip = await StartProgramAsync(CommandFor(snipPath, ["disk"], screenCase.Arguments, SnipShellRecord), screenCase.Size);
        }
        catch
        {
            await upstream.DisposeAsync();
            throw;
        }

        gdu = upstream;
    }

    private async Task<PtySession> StartProgramAsync(ProcessCommand command, TerminalSize size)
    {
        if (OperatingSystem.IsWindows())
        {
            return ConPtySession.Start(command, size);
        }

        PtyDriver driver = new(size) { StandardInputIsTerminal = true, StandardOutputIsTerminal = true };
        return await driver.StartAsync(command, cancellation);
    }

    private static void WriteExportOfTree(string tree, string name)
    {
        string root = JsonEncodedText.Encode(Path.Combine(tree, "t")).ToString();
        File.WriteAllText(Path.Combine(tree, name), $$"""
            [1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":1704164645},
            [{"name":"{{root}}","mtime":1704164645},
            {"name":"exported-only.txt","asize":3000,"dsize":4096,"mtime":1704264645}]]
            """);
    }

    /// <summary>Waits for the first screen.</summary>
    /// <param name="text">A text only the finished screen shows.</param>
    /// <returns>A task that ends when both show it and are the same.</returns>
    public Task ShowAsync(string text) => WaitForSameScreenAsync(GduScreenText.Contains(text), $"'{text}'", StartTimeout);

    /// <summary>Presses a key and waits for a text the key brings.</summary>
    /// <param name="key">The key: a character, or a name <see cref="PtyScript.Press"/> knows.</param>
    /// <param name="text">A text the screen did not show before.</param>
    /// <returns>A task that ends when both show it and are the same.</returns>
    public Task PressAsync(string key, string text) => PressAsync(key, GduScreenText.Contains(text), $"'{text}'");

    /// <summary>Presses a key and waits for the screen it leads to.</summary>
    /// <param name="key">The key, as for the other overload.</param>
    /// <param name="condition">What the screen then shows and did not show before.</param>
    /// <param name="expectation">What the condition asks for, for a failure message.</param>
    /// <returns>A task that ends when both meet it and are the same.</returns>
    public Task PressAsync(string key, Func<ScreenFrame, bool> condition, string expectation)
    {
        Assert.IsFalse(condition(gdu.CopyScreen()), $"{expectation} was on the screen before {key} was pressed, so waiting for it proves nothing.");
        Send(key);
        return WaitForSameScreenAsync(condition, $"{expectation} after {key}", KeyTimeout);
    }

    /// <summary>Presses keys whose screens no text tells apart, and compares the screens after each.</summary>
    /// <param name="condition">What every one of those screens shows.</param>
    /// <param name="expectation">What the condition asks for, for a failure message.</param>
    /// <param name="keys">The keys, as for the other overloads.</param>
    /// <returns>A task that ends when both meet it and are the same after the last key.</returns>
    public async Task PressInTurnAsync(Func<ScreenFrame, bool> condition, string expectation, params string[] keys)
    {
        foreach (string key in keys)
        {
            Send(key);

            // Long enough for a key to be drawn; a screen drawn later still is compared after the next one.
            await Task.Delay(CompareInterval * 8, cancellation);
            await WaitForSameScreenAsync(condition, $"{expectation} after {key}", KeyTimeout);
        }
    }

    /// <summary>Presses one key, then another until the screen is the one looked for, comparing the screens after each.</summary>
    /// <param name="first">The key to start with.</param>
    /// <param name="next">The key to repeat, at most as often as the screen has rows.</param>
    /// <param name="condition">What the screen looked for shows.</param>
    /// <param name="expectation">What the condition asks for, for a failure message.</param>
    /// <returns>A task that ends when both meet it and are the same.</returns>
    public async Task PressUntilAsync(string first, string next, Func<ScreenFrame, bool> condition, string expectation)
    {
        Send(first);
        for (int presses = 0; presses < gdu.CopyScreen().Size.Rows; presses++)
        {
            // Long enough for a key to be drawn; a screen drawn later still is compared after the next one.
            await Task.Delay(CompareInterval * 8, cancellation);
            await WaitForSameScreenAsync(_ => true, $"{next} pressed {presses} times", KeyTimeout);
            if (condition(gdu.CopyScreen()))
            {
                return;
            }

            Send(next);
        }

        Assert.Fail($"{expectation} was never on the screen:\n{gdu.CopyScreen()}");
    }

    /// <summary>
    /// Presses a key that would delete, empty, view or start something elsewhere, only while both list the archive and the config file
    /// turns these keys off.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="archive">The end of the path that is listed: the archive's name, or a directory's in it after that.</param>
    /// <param name="text">The refusal.</param>
    /// <returns>A task that ends when both show it and are the same.</returns>
    public Task PressInArchiveAsync(string key, string archive, string text)
    {
        Assert.Contains(key, KeysRefusedInArchives);
        Assert.IsTrue(areKeysTurnedOff, "The config file has to turn deleting, viewing and starting programs off.");
        Assert.EndsWith(archive + PathEnd, gdu.CopyScreen().RowText(PathRow).TrimEnd());
        Assert.EndsWith(archive + PathEnd, snip.CopyScreen().RowText(PathRow).TrimEnd());
        SendBytes(key);
        return WaitForSameScreenAsync(GduScreenText.Contains(text), $"'{text}' after {key}", KeyTimeout);
    }

    /// <summary>Presses b, which runs <see cref="StandInShell"/> in both, types a line for it, and waits for the listing again.</summary>
    /// <param name="typed">The line, in ASCII.</param>
    /// <param name="text">A text of the listing.</param>
    /// <remarks>Once in a session: the prompt would otherwise be the last one, still on the screen the UI gives back.</remarks>
    /// <returns>What gdu's stand-in shell wrote down, and what snip's did.</returns>
    public async Task<(string Upstream, string Snip)> RunShellAsync(string typed, string text)
    {
        Assert.IsTrue(hasStandInShell, "Without a stand-in, b would start a real shell.");
        SendBytes("b");
        await gdu.WaitForScreenAsync(GduScreenText.Contains(StandInShell.Prompt), "gdu's stand-in shell", StartTimeout, cancellation);
        await snip.WaitForScreenAsync(GduScreenText.Contains(StandInShell.Prompt), "snip's stand-in shell", StartTimeout, cancellation);
        byte[] line = Encoding.ASCII.GetBytes(typed + "\r");
        gdu.Send(line);
        snip.Send(line);
        await WaitForSameScreenAsync(GduScreenText.Contains(text), $"'{text}' after the shell", KeyTimeout);
        return (File.ReadAllText(Path.Combine(temporary.FullName, GduShellRecord)), File.ReadAllText(Path.Combine(temporary.FullName, SnipShellRecord)));
    }

    /// <summary>Presses a key snip may not have ported; the test ends Inconclusive when snip says so.</summary>
    /// <param name="key">The key.</param>
    /// <param name="text">What gdu then shows.</param>
    /// <param name="task">The task that ports it.</param>
    /// <returns>A task that ends when both show it and are the same.</returns>
    public async Task PressUnlessNotPortedAsync(string key, string text, string task)
    {
        Send(key);
        await gdu.WaitForScreenAsync(GduScreenText.Contains(text), $"'{text}' after {key} in gdu", KeyTimeout, cancellation);
        Func<ScreenFrame, bool> says = GduScreenText.Contains("not yet ported from gdu");
        await snip.WaitForScreenAsync(screen => says(screen) || GduScreenText.Contains(text)(screen), $"'{text}' after {key} in snip", KeyTimeout, cancellation);
        if (says(snip.CopyScreen()))
        {
            Assert.Inconclusive($"{task}: snip disk says that {key} is not yet ported.");
        }

        await WaitForSameScreenAsync(GduScreenText.Contains(text), $"'{text}' after {key}", KeyTimeout);
    }

    /// <summary>Gives both terminals another size and waits for the screen redrawn for it.</summary>
    /// <param name="size">The size.</param>
    /// <param name="condition">What only the redrawn screen shows.</param>
    /// <param name="expectation">What the condition asks for, for a failure message.</param>
    /// <returns>A task that ends when both meet it and are the same.</returns>
    public async Task ResizeAsync(TerminalSize size, Func<ScreenFrame, bool> condition, string expectation)
    {
        await gdu.ResizeAsync(size, cancellation);
        await snip.ResizeAsync(size, cancellation);
        await WaitForSameScreenAsync(condition, $"{expectation} at {size.Columns} by {size.Rows}", KeyTimeout);
    }

    /// <summary>
    /// Sends what a terminal reports of the mouse and compares the screens. It waits first, so that the click before makes no
    /// double click of this one.
    /// </summary>
    /// <param name="mouse">The clicks and turns of the wheel, which delete, view and start nothing with the config file of <see cref="GduScreenCase.KeysTurnedOff"/>.</param>
    /// <param name="condition">What the screens then show.</param>
    /// <param name="expectation">What the condition asks for, for a failure message.</param>
    /// <returns>A task that ends when both meet it and are the same.</returns>
    public async Task SendMouseAsync(MouseInput mouse, Func<ScreenFrame, bool> condition, string expectation)
    {
        Assert.IsTrue(areKeysTurnedOff, "The config file has to turn deleting, viewing and starting programs off.");
        await Task.Delay(CompareInterval * 32, cancellation);
        // One report at a time, as a terminal writes them: gdu has missed one of several written at once.
        foreach (string report in mouse.Reports.Split('\e', StringSplitOptions.RemoveEmptyEntries))
        {
            byte[] bytes = Encoding.ASCII.GetBytes("\e" + report);
            gdu.Send(bytes);
            snip.Send(bytes);
            await Task.Delay(CompareInterval, cancellation);
        }

        // Long enough for the report to be drawn; a screen drawn later still is compared after the next one.
        await Task.Delay(CompareInterval * 8, cancellation);
        await WaitForSameScreenAsync(condition, expectation, KeyTimeout);
    }

    /// <summary>Writes a file into the tree both programs list, for a key that scans again.</summary>
    /// <param name="path">The file's path, relative to the root of the tree.</param>
    /// <param name="size">Its size in bytes.</param>
    public void WriteFile(string path, int size)
    {
        File.WriteAllText(Path.Combine(TreePath, path), new string('x', size));
        expectedTree = ListTree();
    }

    /// <summary>Deletes a directory, with everything in it, from the tree both programs list, for a key that scans again.</summary>
    /// <param name="path">The directory's path, relative to the root of the tree.</param>
    public void DeleteDirectory(string path)
    {
        Directory.Delete(Path.Combine(TreePath, path), recursive: true);
        expectedTree = ListTree();
    }

    /// <summary>Presses the key that quits, then compares the exit code and the screen left behind, and that the tree is untouched.</summary>
    /// <param name="key">The key.</param>
    /// <returns>gdu's screen left behind.</returns>
    public Task<ScreenFrame> QuitAsync(string key)
    {
        Send(key);
        return ExitAsync(expectedExitCode: 0, KeyTimeout);
    }

    /// <summary>Waits until both have ended by themselves, without the UI, and compares the exit code and the screen left behind.</summary>
    /// <param name="exitCode">The exit code gdu gives.</param>
    /// <returns>gdu's screen left behind.</returns>
    public Task<ScreenFrame> EndWithoutUiAsync(int exitCode) => ExitAsync(exitCode, StartTimeout);

    /// <summary>Ends both programs, whatever state they are in, and deletes the tree.</summary>
    /// <returns>A task that ends then.</returns>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await gdu.DisposeAsync();
        }
        finally
        {
            await snip.DisposeAsync();
            temporary.Delete(recursive: true);
        }
    }

    private void Send(string key)
    {
        if (!HarmlessKeys.Contains(key))
        {
            throw new ArgumentException($"The key '{key}' is not one of those that only look.", nameof(key));
        }

        SendBytes(key);
    }

    private void SendBytes(string key)
    {
        byte[] bytes = Encoding.ASCII.GetBytes(key.Length == 1 ? key : PtyScript.BytesOfKey(key));
        gdu.Send(bytes);
        snip.Send(bytes);
    }

    // Both programs may still be drawing when the text appears, so the screens are compared until they are the same.
    private async Task WaitForSameScreenAsync(Func<ScreenFrame, bool> condition, string expectation, TimeSpan timeout)
    {
        await gdu.WaitForScreenAsync(condition, $"{expectation} in gdu", timeout, cancellation);
        await snip.WaitForScreenAsync(condition, $"{expectation} in snip", timeout, cancellation);
        long started = Stopwatch.GetTimestamp();
        string differences;
        while ((differences = DescribeCurrentDifferences(condition)).Length > 0)
        {
            Assert.IsLessThan(KeyTimeout, Stopwatch.GetElapsedTime(started), $"The screens with {expectation} differ. {differences}");
            await Task.Delay(CompareInterval, cancellation);
        }
    }

    private string DescribeCurrentDifferences(Func<ScreenFrame, bool> condition)
    {
        ScreenFrame upstream = gdu.CopyScreen();
        ScreenFrame actual = snip.CopyScreen();
        string differences = GduScreenComparison.DescribeDifferences(upstream, actual);
        return differences.Length == 0 && !condition(upstream) ? $"Neither shows it any more:\n{upstream}" : differences;
    }

    private async Task<ScreenFrame> ExitAsync(int expectedExitCode, TimeSpan timeout)
    {
        PtyResult upstream = await CollectAsync("gdu", gdu, timeout);
        PtyResult actual = await CollectAsync("snip", snip, timeout);
        Assert.AreEqual(expectedExitCode, upstream.ExitCode, "gdu's exit code");
        Assert.AreEqual(upstream.ExitCode, actual.ExitCode, "snip's exit code");
        Assert.AreEqual(string.Empty, GduScreenComparison.DescribeDifferences(upstream.PrimaryFrame, actual.PrimaryFrame), "the screens left behind");
        Assert.AreSequenceEqual(expectedTree, ListTree(), "the tree");
        return upstream.PrimaryFrame;
    }

    // Each time is read from the entry itself: NTFS brings the copy a directory listing gives up to date later.
    private string[] ListTree() =>
    [
        .. new DirectoryInfo(TreePath).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
            .Select(entry => string.Create(CultureInfo.InvariantCulture, $"{entry.FullName} {(entry as FileInfo)?.Length} {File.GetLastWriteTimeUtc(entry.FullName):O}"))
            .Order(StringComparer.Ordinal),
    ];

    private async Task<PtyResult> CollectAsync(string name, PtySession session, TimeSpan timeout)
    {
        Assert.IsTrue(await session.WaitForExitAsync(timeout, cancellation), $"{name} did not exit. The screen was:\n{session.CopyScreen()}");
        return await session.CollectResultAsync([], wasKilled: false);
    }

    private ProcessCommand CommandFor(string program, string[] subcommand, IReadOnlyList<string> arguments, string shellRecord)
    {
        string home = Path.Combine(temporary.FullName, HomeDirectory);

        // COMSPEC as well, so that no real shell starts even if --shell were not heeded.
        string[] shell = hasStandInShell ? ["--shell", StandInShell.ExecutablePath] : [];
        KeyValuePair<string, string?>[] shellVariables = hasStandInShell
            ? [new("COMSPEC", StandInShell.ExecutablePath), new(StandInShell.RecordVariable, Path.Combine(temporary.FullName, shellRecord))]
            : [];

        // gdu asks before it quits once a scan took three seconds, as one does on a busy computer.
        return new ProcessCommand(program, [.. subcommand, "--config-file", Path.Combine(temporary.FullName, ConfigFile), "--no-confirm-quit", .. shell, .. arguments], TreePath)
        {
            Environment = HomeVariables.Select(name => (Name: name, Value: (string?)home))
                // A Windows console has no TERM; a Linux terminal needs one, and gets that of the pseudo-terminal.
                .Append((Name: "TERM", Value: OperatingSystem.IsWindows() ? null : "xterm-256color"))
                .Concat(RemovedVariables.Select(name => (Name: name, Value: (string?)null)))
                .Concat(shellVariables.Select(variable => (Name: variable.Key, variable.Value)))
                .ToDictionary(variable => variable.Name, variable => variable.Value),
        };
    }
}
