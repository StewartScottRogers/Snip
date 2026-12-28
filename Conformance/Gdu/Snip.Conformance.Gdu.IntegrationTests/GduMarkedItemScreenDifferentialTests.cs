using System.Globalization;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Marks items in the terminal UIs of the pinned gdu 6.0.0 and then of <c>snip disk</c>, deletes, empties or trashes them, and compares the screens
/// after each key and the files left. Both run on Windows and Linux, one after the other on the same tree at the same path, made again for each.
/// </summary>
/// <remarks>
/// These keys delete files: the only root either program gets is the tree in a temporary directory of the test's own, which holds the
/// config file and home directory too.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
public sealed class GduMarkedItemScreenDifferentialTests
{
    private const string DeletionAllowed = "no-view-file: true\nno-spawn-shell: true\n";
    private const string DeletionRefused = "no-delete: true\n" + DeletionAllowed;

    // Long enough for the rest of a screen whose footer, its last row, is there.
    private static readonly TimeSpan Settling = TimeSpan.FromMilliseconds(400);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);
    private static readonly DateTime Modified = new(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

    private static readonly string[] ClearedVariables =
        ["COLORTERM", "NO_COLOR", "TCELL_TRUECOLOR", "TCELL_ALTSCREEN", "COLUMNS", "LINES", "BLOCK_SIZE", "BLOCKSIZE", "GDU_ALLOW_DELETE_WITH_FILTER", "XDG_DATA_HOME"];

    private string _top = string.Empty;

    public TestContext TestContext { get; set; } = null!;

    private string TreePath => Path.Join(_top, "tree");

    [TestInitialize]
    public void CreateTop() => _top = Directory.CreateTempSubdirectory("snip-gdu-marked-").FullName;

    [TestCleanup]
    public void DeleteTop() => Directory.Delete(_top, recursive: true);

    /// <summary>Marked rows that are selected, ignored, filtered, scrolled to and unmarked; <see cref="GduMarkedRowScreenDifferentialTests"/> has more on Windows.</summary>
    [TestMethod]
    [DataRow(130, 14)]
    [DataRow(130, 14, "--no-color")]
    [DataRow(130, 7, "-C", "-M")]
    [DataRow(45, 6, "--no-color")]
    public async Task MarkedItems_Drawn_LookAsInGdu(int columns, int rows, params string[] options) => await AssertSameAsync(
        new TerminalSize(columns, rows),
        DeletionRefused,
        options,
        new Step(" ", "Selected items: 1 "),
        new Step(" ", "Selected items: 2 "),
        new Step("  ", "Selected items: 4 "),
        new Step("G ", "Selected items: 5 "),
        new Step("k", "Selected items: 5 "),
        new Step("k ", "Selected items: 6 "),
        new Step("g", "Selected items: 6 "),
        new Step("I", "Selected items: 6 "),
        new Step("I", "Selected items: 6 "),
        new Step("k ", "Selected items: 5 "),
        new Step("c", "Selected items: 5 "),
        new Step("G", "Selected items: 5 "),
        new Step(" ", "Selected items: 4 "),
        new Step("/i\r", "Name: i"),
        new Step(" ", "✓"),

        // The filter is "in" now, of which a narrow window shows the end.
        new Step("/n", "Name: in without a check mark", screen => (GduScreenText.Contains("Name: in")(screen) || GduScreenText.Contains("Name: n")(screen)) && GduScreenText.Lacks("✓")(screen)),
        new Step("\e", "no filter", GduScreenText.Lacks("Name: ")));

    [TestMethod]
    [DataRow(110)]
    [DataRow(110, "--no-color")]
    [DataRow(45)]
    public async Task MarkedItems_Deleted_AreGoneFromTheCountAsInGdu(int columns, params string[] options) => await AssertSameAsync(
        SizeOf(columns),
        DeletionAllowed,
        options,
        new Step(" ", "Selected items: 1 "),
        new Step(" ", "Selected items: 2 "),
        new Step("d", "want to delete 2 "),
        new Step("\e", "2 marked again", GduScreenText.Lacks("  yes  ")),
        new Step("d", "want to delete 2 "),
        new Step("\t\r", "neither item", screen => GduScreenText.Lacks("big.bin")(screen) && GduScreenText.Lacks("Selected items")(screen) && GduScreenText.Contains("mid.txt")(screen)),
        new Step(" ", "Selected items: 1 "),
        new Step("d", "want to delete 1 "),
        new Step("\t\r", "one item less", screen => GduScreenText.Lacks("日本語")(screen) && GduScreenText.Lacks("Selected items")(screen) && GduScreenText.Contains("mid.txt")(screen)));

    [TestMethod]
    [DataRow(110)]
    [DataRow(110, "--no-color")]
    public async Task MarkedItems_Emptied_AreNoLongerMarkedAsInGdu(int columns, params string[] options) => await AssertSameAsync(
        SizeOf(columns),
        DeletionAllowed,
        options,
        new Step(" ", "Selected items: 1 "),
        new Step(" ", "Selected items: 2 "),
        new Step("e", "want to empty 2 "),
        new Step("\t\r", "two empty items", screen => GduScreenText.Lacks("Selected items")(screen) && GduScreenText.Lacks("  yes  ")(screen) && GduScreenText.Lacks("293.0 KiB")(screen) && GduScreenText.Contains("Total disk usage")(screen)));

    [TestMethod]
    [DataRow(110)]
    [DataRow(110, "--no-color")]
    public async Task MarkedItems_DeletionRefused_StayMarkedAsInGdu(int columns, params string[] options) => await AssertSameAsync(
        SizeOf(columns),
        DeletionRefused,
        options,
        new Step(" ", "Selected items: 1 "),
        new Step(" ", "Selected items: 2 "),
        new Step("d", "Deletion is disabled"),
        new Step(" ", "Selected items: 3 "));

    /// <summary>The second item cannot be emptied, so the first is unmarked and the others stay marked. What the error says is not compared.</summary>
    [TestMethod]
    public async Task MarkedItems_OneFails_LeavesTheOthersMarkedAsInGdu() => await AssertSameAsync(
        SizeOf(110),
        DeletionAllowed,
        ["-a"],
        new Step("n", "Sorting by: name asc"),
        new Step("Gk", "the link", GduScreenText.Selects("z-link")),
        new Step(" ", "Selected items: 1 "),
        new Step("kk", "the row above the link", GduScreenText.Selects("tiny")),
        new Step(" ", "Selected items: 2 "),
        new Step("e", "want to empty 2 "),
        new Step("\t\r", "Can't") { IsCompared = false },
        new Step("\r", "Selected items: 1 "));

    /// <summary>
    /// D on the selected item and on two marked ones: on Windows both say there is no trash, on Linux both move them into the
    /// trash below the home directory of the test (<c>XDG_DATA_HOME</c> is cleared).
    /// </summary>
    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    public async Task Items_MovedToTheTrash_AreAsInGdu(string marking) => await AssertSameAsync(
        SizeOf(110),
        DeletionAllowed,
        [],
        new Step(marking + "D", "want to move to trash"),
        new Step("\t\r", "the trash is done", IsTrashingDone));

    /// <summary>A <c>--trash-command</c> that fails, and one that removes the item. On Windows gdu runs neither.</summary>
    [TestMethod]
    [DataRow("echo boom >&2; false")]
    [DataRow("rm -- $1")]
    public async Task Items_GivenToATrashCommand_AreAsInGdu(string command) => await AssertSameAsync(
        SizeOf(110),
        DeletionAllowed,
        ["--trash-command", command],
        new Step("D", "want to move to trash"),
        new Step("\t\r", "the command is done", IsTrashingDone));

    private static bool IsTrashingDone(ScreenFrame screen) =>
        GduScreenText.Lacks("  yes  ")(screen) && GduScreenText.Lacks("Moving To Trash")(screen) && GduScreenText.Contains("Total disk usage")(screen);

    private async Task AssertSameAsync(TerminalSize size, string configuration, string[] options, params Step[] steps)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if ((gdu is null ? $"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1." : FindMissingTerminal()) is string reason)
        {
            Assert.Inconclusive(reason);
        }

        await File.WriteAllTextAsync(Path.Join(_top, "gdu.yaml"), configuration, TestContext.CancellationToken);
        Directory.CreateDirectory(Path.Join(_top, "home"));
        string snip = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");
        (List<ScreenFrame> expected, string[] expectedFiles) = await RunAsync(gdu!, [], options, size, steps);
        (List<ScreenFrame> actual, string[] actualFiles) = await RunAsync(snip, ["disk"], options, size, steps);

        for (int index = 0; index < steps.Length; index++)
        {
            string differences = steps[index].IsCompared ? GduScreenComparison.DescribeDifferences(expected[index], actual[index]) : string.Empty;
            Assert.AreEqual(string.Empty, differences, string.Create(CultureInfo.InvariantCulture, $"step {index + 1}, {steps[index].Expectation}"));
        }

        Assert.AreSequenceEqual(expectedFiles, actualFiles, "the files left");
    }

    private static TerminalSize SizeOf(int columns) => new(columns, Rows: 14);

    private static string? FindMissingTerminal() => OperatingSystem.IsWindows() ? null : PtyDriver.FindUnavailableReason();

    // Gives the screen after each step, and the files left with their lengths.
    private async Task<(List<ScreenFrame> Screens, string[] Files)> RunAsync(string program, string[] subcommand, string[] options, TerminalSize size, Step[] steps)
    {
        MakeTree();
        string home = Path.Join(_top, "home");
        ProcessCommand command = new(program, [.. subcommand, "--config-file", Path.Join(_top, "gdu.yaml"), "--no-confirm-quit", .. options, TreePath], _top)
        {
            Environment = new[] { "HOME", "USERPROFILE", "APPDATA", "LOCALAPPDATA", "XDG_CONFIG_HOME" }.Select(name => (Name: name, Value: (string?)home))
                .Concat(ClearedVariables.Select(name => (Name: name, Value: (string?)null)))
                .ToDictionary(variable => variable.Name, variable => variable.Value),
        };
        Step[] all = [new Step(string.Empty, "Total disk usage"), .. steps];
        List<ScreenFrame> screens = OperatingSystem.IsWindows() ? await RunOnWindowsAsync(command, size, all) : await RunOnLinuxAsync(command, size, all);
        string[] files =
        [
            .. new DirectoryInfo(TreePath).EnumerateFileSystemInfos("*", SearchOption.AllDirectories)
                .Select(entry => string.Create(CultureInfo.InvariantCulture, $"{entry.FullName} {(entry as FileInfo)?.Length}"))
                .Order(StringComparer.Ordinal),
        ];
        return (screens[1..], files);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private async Task<List<ScreenFrame>> RunOnWindowsAsync(ProcessCommand command, TerminalSize size, Step[] steps)
    {
        List<ScreenFrame> screens = [];
        await using ConPtySession session = ConPtySession.Start(command, size);
        foreach (Step step in steps)
        {
            session.Send(System.Text.Encoding.ASCII.GetBytes(step.Keys));
            await session.WaitForScreenAsync(screen => IsDone(step, screen, screens), step.Expectation, Patience, TestContext.CancellationToken);
            await Task.Delay(Settling, TestContext.CancellationToken);
            screens.Add(session.CopyScreen());
        }

        session.Send("q"u8.ToArray());
        Assert.IsTrue(await session.WaitForExitAsync(Patience, TestContext.CancellationToken), $"The program did not exit:\n{session.CopyScreen()}");
        return screens;
    }

    private async Task<List<ScreenFrame>> RunOnLinuxAsync(ProcessCommand command, TerminalSize size, Step[] steps)
    {
        List<ScreenFrame> screens = [];
        PtyScript script = new() { ExitTimeout = Patience };
        foreach (Step step in steps)
        {
            script.Type(step.Keys).WaitForScreen(screen => IsDone(step, screen, screens), step.Expectation, Patience).Pause(Settling).WaitForScreen(Keep, step.Expectation, Patience);
        }

        PtyResult result = await new PtyDriver(size) { StandardInputIsTerminal = true, StandardOutputIsTerminal = true }.RunAsync(command, script.Type("q"), TestContext.CancellationToken);
        Assert.AreEqual(0, result.ExitCode);
        return screens;

        bool Keep(ScreenFrame screen)
        {
            screens.Add(CopyOf(screen));
            return true;
        }
    }

    // A script gets the terminal's own frame, which later output changes.
    private static ScreenFrame CopyOf(ScreenFrame screen)
    {
        ScreenFrame copy = new(screen.Size);
        foreach ((int row, int column) in Enumerable.Range(0, screen.Size.Rows).SelectMany(row => Enumerable.Range(0, screen.Size.Columns).Select(column => (row, column))))
        {
            if (screen[row, column].Width > 0)
            {
                copy.Put(row, column, screen[row, column]);
            }
        }

        return copy;
    }

    // Every step changes the screen, so one that is still as it was has not been drawn again, whatever it shows.
    private static bool IsDone(Step step, ScreenFrame screen, List<ScreenFrame> earlier) =>
        step.Condition(screen) && (earlier.Count == 0 || GduScreenComparison.DescribeDifferences(earlier[^1], screen).Length > 0);

    private void MakeTree()
    {
        if (Directory.Exists(TreePath))
        {
            Directory.Delete(TreePath, recursive: true);
        }

        Write("big.bin", 300_000);
        Write("a/one.txt", 70_000);
        Write("a/b/two.json", 9_000);
        Write("mid.txt", 40_000);
        Write("c/x.yaml", 20_000);
        Write("tiny", 300);
        Write("日本語の名前", 4_200);
        File.CreateSymbolicLink(Path.Join(TreePath, "z-link"), "tiny");
        foreach (string directory in new[] { "a/b", "a", "c" })
        {
            Directory.SetLastWriteTimeUtc(Path.Join(TreePath, directory), Modified);
        }

        new FileInfo(Path.Join(TreePath, "z-link")).LastWriteTimeUtc = Modified;
    }

    private void Write(string name, int length)
    {
        string path = Path.Join(TreePath, name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (FileStream file = File.Create(path))
        {
            // Bytes that a compressed folder cannot make smaller, on the disk before gdu asks how much of it they use.
            byte[] content = new byte[length];
            new Random(length).NextBytes(content);
            file.Write(content);
            file.Flush(flushToDisk: true);
        }

        File.SetLastWriteTimeUtc(path, Modified);
    }

    /// <summary>Keys, and what the screen shows once they are done.</summary>
    /// <param name="Keys">The keys as a terminal sends them.</param>
    /// <param name="Expectation">The text, or what the condition asks for.</param>
    /// <param name="Condition">What the screen has to meet.</param>
    private sealed record Step(string Keys, string Expectation, Func<ScreenFrame, bool> Condition)
    {
        public Step(string keys, string text)
            : this(keys, text, GduScreenText.Contains(text))
        {
        }

        /// <summary>Gets a value indicating whether the screens are compared.</summary>
        public bool IsCompared { get; init; } = true;
    }
}
