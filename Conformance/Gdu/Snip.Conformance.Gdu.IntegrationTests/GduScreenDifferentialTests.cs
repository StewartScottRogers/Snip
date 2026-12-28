using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Sends the same keys to the terminal UIs of <c>snip disk</c> and the pinned gdu 6.0.0 in pseudo-terminals, on Windows and Linux, and
/// compares their screens after each: every character, its colours and weight, and the background of blank cells (ADR-0310). Then it
/// compares the exit code and the screen left behind. Inconclusive when gdu is not installed.
/// </summary>
/// <remarks>
/// Known differences (ADR-0196, KnownDifferences.txt): the help of <c>snip disk</c> marks the keys not yet ported, which
/// <see cref="GduScreens"/> passes over; those keys do nothing but say so (<see cref="Key_NotYetPorted_IsInconclusiveUntilItsTaskIsDone"/>);
/// and a path too long for the terminal may be cut off in another place (BL-574), which it passes over too.
/// Not compared, because they pass by or a busy computer decides them: the progress of a scan, the box shown while an export is read,
/// and the question gdu asks before it quits after a scan of three seconds, which every case turns off.
/// The cases run one at a time: each runs two programs and their console hosts, and side by side they leave a busy computer no threads for the waits.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows | OperatingSystems.Linux)]
public sealed class GduScreenDifferentialTests
{
    // Every item of a listing has a size, count and time of its own: gdu puts equal ones in the order its scan happens to find them.
    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/big.bin", 300_000, Day(20))
        .AddFileOfSize("t/a/one.txt", 70_000, Day(12))
        .AddFileOfSize("t/a/b/two.json", 5_000, Day(14))
        .AddFileOfSize("t/c/x.yaml", 1_000, Day(8))
        .AddDirectory("t/c/empty", Day(3))
        .AddFile("export.json", """
            [1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":1704164645},
            [{"name":"/exported","mtime":1704164645},
            {"name":"first.txt","asize":3000,"dsize":4096,"mtime":1704264645},
            [{"name":"folder","mtime":1704364645},
            {"name":"second.txt","asize":9000,"dsize":12288,"mtime":1704464645}]]]
            """)
        .AddFile("broken.json", "[1,2,{\"progname\":");

    private static readonly TerminalSize Wide = new(Columns: 110, Rows: 24);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Listing_OpenDirectoriesAndLeaveThem_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("enter", "one.txt");
        await screens.PressAsync("G", GduScreenText.Selects("/b"), "/b selected");
        await screens.PressAsync("right", "two.json");
        await screens.PressAsync("left", "one.txt");
        await screens.PressAsync("h", "big.bin");
        await screens.PressAsync("end", GduScreenText.Selects("/c"), "/c selected");
        await screens.PressAsync("l", "/empty");
        await screens.PressAsync("enter", "big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_LongerThanTheScreen_ScrollsAsGdu()
    {
        FixtureTreeBuilder tree = new();
        foreach (int number in Enumerable.Range(1, 60))
        {
            tree.AddFileOfSize($"t/file{number:00}", 10_000 + (number * 100));
        }

        await using GduScreens screens = await StartAsync(new GduScreenCase(tree, "t"));
        await screens.ShowAsync("file60");
        await screens.PressAsync("page-down", GduScreenText.Lacks("file60"), "a listing without file60");
        await screens.PressAsync("G", GduScreenText.Selects("file01"), "file01 selected");
        await screens.PressAsync("k", GduScreenText.Selects("file02"), "file02 selected");
        await screens.PressAsync("page-up", GduScreenText.Lacks("file01"), "a listing without file01");
        await screens.PressAsync("home", GduScreenText.Selects("file60"), "file60 selected");
        await screens.PressAsync("G", GduScreenText.Selects("file01"), "file01 selected");
        await screens.PressAsync("g", GduScreenText.Selects("file60"), "file60 selected");
        await screens.PressAsync("j", GduScreenText.Selects("file59"), "file59 selected");
        await screens.PressAsync("up", GduScreenText.Selects("file60"), "file60 selected");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_EveryToggle_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t") { Size = Wide });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("B", "██████████▏big.bin");
        await screens.PressAsync("B", GduScreenText.Lacks("██████████▏big.bin"), "a bar that is not full");
        await screens.PressAsync("m", "▏2024-");
        await screens.PressAsync("c", "  3 2024-");
        await screens.PressAsync("m", GduScreenText.Lacks("2024-"), "no times");
        await screens.PressAsync("c", "▏/a");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        string totalWithoutA = "Total disk usage: " + ShownHere(windows: "293.9 KiB", linux: "308.0 KiB");
        await screens.PressAsync("I", totalWithoutA);
        await screens.PressAsync("I", GduScreenText.Lacks(totalWithoutA), "the whole total");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_ApparentSizeToggled_LooksAsGdu()
    {
        // The export's disk usage and apparent size differ, on any file system.
        await using GduScreens screens = await StartAsync("-f", "export.json");
        await screens.ShowAsync("first.txt");
        await screens.PressAsync("a", "8.8 KiB");
        await screens.PressAsync("a", GduScreenText.Lacks("8.8 KiB"), "disk usage");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_EverySort_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t") { Size = Wide });
        await screens.ShowAsync("Sorting by: size desc");
        await screens.PressAsync("n", "Sorting by: name asc");
        await screens.PressAsync("n", "Sorting by: name desc");
        await screens.PressAsync("s", "Sorting by: size asc");
        await screens.PressAsync("s", "Sorting by: size desc");
        await screens.PressAsync("C", "Sorting by: itemCount asc");
        await screens.PressAsync("C", "Sorting by: itemCount desc");
        await screens.PressAsync("M", "Sorting by: mtime asc");
        await screens.PressAsync("M", "Sorting by: mtime desc");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("--no-color")]
    [DataRow("--no-unicode")]
    [DataRow("-C", "--si", "-M")]
    [DataRow("-a", "-B")]
    public async Task Listing_WithOptions_LooksAsGdu(params string[] options)
    {
        await using GduScreens screens = await StartAsync([.. options, "t"]);
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("n", GduScreenText.Orders("/a", "big.bin"), "/a above big.bin");
        await screens.PressAsync("enter", "one.txt");
        await screens.PressAsync("?", "Move cursor up/down");
        await screens.PressAsync("esc", GduScreenText.Lacks("Move cursor up/down"), "no help");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("header: {hidden: false}\n  use-old-size-bar: false")]
    [DataRow("header: {hidden: true}\n  use-old-size-bar: true")]
    public async Task Listing_EveryStyleAndSortingKey_LooksAsGdu(string shape)
    {
        string configuration = $$"""
            style:
              {{shape}}
              footer: {text-color: white, background-color: "#112233", number-color: yellow}
              selected-row: {text-color: black, background-color: aqua}
              marked: {text-color: black, background-color: orange}
              result-row: {number-color: lime, directory-color: "#ff00ff"}
              progress-modal: {current-item-path-max-len: 5, show-disk-progress-bar: false}
              show-bar-percentage: true
              show-item-count-bar: true
            sorting: {by: name, order: asc}
            """;
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "-C", "-f", "export.json") { Size = Wide, Configuration = configuration });
        await screens.ShowAsync("Sorting by: name asc");
        await screens.PressAsync("n", "Sorting by: name desc");
        await screens.PressAsync("enter", "second.txt");
        await screens.PressAsync("left", "first.txt");
        await screens.PressAsync("I", "  0.0%");
        await screens.PressAsync("s", "Sorting by: size asc");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("style:\n  result-row: {number-color: \"\\e[31mX\", directory-color: \"a b\"}\n")]
    [DataRow("style:\n  footer: {text-color: \"\\e[31mX\", number-color: nosuch}\n  selected-row: {background-color: \"#12\"}\n")]
    [DataRow("style:\n  header: {text-color: red, background-color: nosuch}\n  result-row: {number-color: \"red:blue\", directory-color: \"-\"}\n")]
    [DataRow("sorting: {by: \"no[red]such\", order: up}\n")]
    public async Task Listing_StyleAndSortingGduDoesNotKnow_LooksAsGdu(string configuration)
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "-f", "export.json") { Size = Wide, Configuration = configuration });
        await screens.ShowAsync("first.txt");
        await screens.PressAsync("a", "8.8 KiB");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("style: {footer: {background-color: red}, header: {text-color: yellow}, result-row: {number-color: lime}}\n")]
    public async Task Listing_StyleWithNoColor_LooksAsGdu(string configuration)
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--no-color", "t") { Configuration = configuration });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("n", GduScreenText.Orders("/a", "big.bin"), "/a above big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_ScannedAgainAfterAFileWasAdded_CorrectsTheTotalsAboveAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("enter", "one.txt");
        screens.WriteFile("t/a/new.bin", 600_000);
        await screens.PressAsync("r", "new.bin");
        await screens.PressAsync("left", GduScreenText.Orders("/a", "big.bin"), "/a above big.bin");
        await screens.QuitAsync("q");
    }

    /// <summary>What cannot be read counts 512 bytes, in the totals above too.</summary>
    [TestMethod]
    public async Task Listing_ScannedAgainAfterItsDirectoryIsGone_CountsItAsGdu()
    {
        await using GduScreens screens = await StartAsync("-a", "t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("enter", "one.txt");
        screens.DeleteDirectory("t/a");
        await screens.PressAsync("r", GduScreenText.Lacks("one.txt"), "a listing without one.txt");
        await screens.PressAsync("left", "512 B");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_ScannedAgainAfterTheRootIsGone_CountsItAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        screens.DeleteDirectory("t");
        await screens.PressAsync("r", GduScreenText.Lacks("big.bin"), "a listing without big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_SeveralRootsScannedAgainAtMultiple_CorrectsTheChangedOneAsGdu()
    {
        await using GduScreens screens = await StartAsync("t/a", "t/c");
        await screens.ShowAsync("Total disk usage");
        screens.WriteFile("t/c/new.bin", 600_000);
        // The roots' paths are too long for their rows, so the size tells that t/c is scanned again.
        await screens.PressAsync("r", ShownHere(windows: "586.9 KiB", linux: "600.0 KiB"));
        await screens.PressAsync("enter", "new.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_OneOfSeveralRootsScannedAgain_CorrectsTheTotalsAboveAsGdu()
    {
        await using GduScreens screens = await StartAsync("t/a", "t/c");
        await screens.ShowAsync("Total disk usage");
        await screens.PressAsync("enter", "one.txt");
        screens.WriteFile("t/a/new.bin", 600_000);
        await screens.PressAsync("r", "new.bin");
        await screens.PressAsync("left", GduScreenText.Lacks("new.bin"), "the roots");
        await screens.QuitAsync("q");
    }

    /// <summary>The export names the tree on the disk but lists a file the disk does not have; <c>r</c> lists what the disk holds.</summary>
    [TestMethod]
    public async Task Export_ScannedAgain_ListsWhatTheDiskHoldsAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "-f", "export-of-t.json") { ExportOfTree = "export-of-t.json" });
        await screens.ShowAsync("exported-only.txt");
        await screens.PressAsync("r", "big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("enter", "one.txt");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Export_WhoseTreeIsNotOnTheDisk_ScannedAgain_IsListedAsGdu()
    {
        await using GduScreens screens = await StartAsync("-f", "export.json");
        await screens.ShowAsync("first.txt");
        await screens.PressAsync("r", GduScreenText.Lacks("first.txt"), "a listing without first.txt");
        await screens.QuitAsync("q");
    }

    /// <summary>
    /// The order and the columns stay, and so does the ignored row's index: the second row is ignored, whichever item the new scan
    /// puts there.
    /// </summary>
    [TestMethod]
    public async Task Listing_ScannedAgainWithSortOrderColumnsAndAnIgnoredRow_KeepsThemAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t") { Size = Wide });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("n", "Sorting by: name asc");
        await screens.PressAsync("m", "▏2024-");
        await screens.PressAsync("c", "  3 2024-");
        await screens.PressAsync("down", GduScreenText.Selects("big.bin"), "big.bin selected");
        string wholeTotal = "Total disk usage: " + ShownHere(windows: "367.2 KiB", linux: "396.0 KiB");
        await screens.PressAsync("I", GduScreenText.Lacks(wholeTotal), "a total without big.bin");

        // By name, the new file comes between /a and big.bin, so it takes the second row.
        screens.WriteFile("t/b.bin", 40_000);
        await screens.PressAsync("r", "b.bin");
        await screens.PressAsync("down", GduScreenText.Selects("b.bin"), "b.bin selected");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_NarrowTerminal_IsCutOffAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "-C", "-M", "t") { Size = new TerminalSize(Columns: 40, Rows: 10) });
        await screens.ShowAsync(ShownHere(windows: "293.0 KiB", linux: "296.0 KiB"));
        await screens.PressAsync("m", "big.bin");
        await screens.PressAsync("?", "gdu help");
        await screens.PressAsync("?", "big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_TerminalResized_IsRedrawnAsGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.ResizeAsync(Wide, GduScreenText.Contains("Sorting by: size desc"), "the whole footer");
        await screens.ResizeAsync(new TerminalSize(Columns: 50, Rows: 12), GduScreenText.Lacks("Items:"), "a footer cut off");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_SeveralRoots_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync("t/a", "t/c");
        await screens.ShowAsync("Total disk usage");
        await screens.PressAsync("enter", "one.txt");
        await screens.PressAsync("left", GduScreenText.Lacks("one.txt"), "the roots");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Listing_RootIsAFile_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync("t/big.bin");
        await screens.ShowAsync("Total disk usage");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Root_ThatDoesNotExist_EndsAsGduWithoutTheUi()
    {
        await using GduScreens screens = await StartAsync("nosuch");
        ScreenFrame left = await screens.EndWithoutUiAsync(exitCode: 1);
        Assert.Contains("Error", left.ToString());
    }

    [TestMethod]
    public async Task Export_Imported_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync("-f", "export.json");
        await screens.ShowAsync("first.txt");
        await screens.PressAsync("enter", "second.txt");
        await screens.PressAsync("h", "first.txt");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Export_Broken_ShowsGdusError()
    {
        await using GduScreens screens = await StartAsync("-f", "broken.json");
        await screens.ShowAsync("Error reading file");
        await screens.PressAsync("enter", GduScreenText.Lacks("Error reading file"), "no error");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("no-delete: true\nno-view-file: true\nno-spawn-shell: true\n")]
    [DataRow("")]
    public async Task Help_TopAndEnd_LooksAsGdu(string configuration)
    {
        // Thirteen rows, so that the end shows no line that the mark of a key not yet ported wraps onto a second row.
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t") { Size = new TerminalSize(Columns: 80, Rows: 13), Configuration = configuration });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("?", "Move cursor up/down");
        await screens.PressAsync("down", GduScreenText.Lacks("Move cursor up/down"), "the help scrolled");
        await screens.PressAsync("G", "Sort by mtime (asc/desc)");
        await screens.PressAsync("q", "big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("Q")]
    [DataRow("ctrl-c")]
    public async Task Quit_InADirectory_LeavesWhatGduLeaves(string key)
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("enter", "one.txt");
        ScreenFrame left = await screens.QuitAsync(key);

        // Q prints the directory's path, which may take several rows.
        Assert.AreEqual(key == "Q", left.ToString().Replace("\n", string.Empty, StringComparison.Ordinal).TrimEnd().EndsWith(Path.Combine("t", "a"), StringComparison.Ordinal));
    }

    [TestMethod]
    [DataRow("BL-543", "/", "Name:")]
    [DataRow("BL-543", "T", "Type:")]
    public async Task Key_NotYetPorted_IsInconclusiveUntilItsTaskIsDone(string task, string key, string text)
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.PressUnlessNotPortedAsync(key, text, task);
        await screens.QuitAsync("ctrl-c");
    }

    private static DateTimeOffset Day(int day) => new(2024, 1, day, 12, 0, 0, TimeSpan.Zero);

    // Disk usage, which both programs show: on Windows gdu takes a file's size for it, and on Linux the blocks of 4,096 bytes that
    // the file and each directory occupy, as the file systems of temporary directories there have them.
    private static string ShownHere(string windows, string linux) => OperatingSystem.IsWindows() ? windows : linux;

    private Task<GduScreens> StartAsync(params string[] arguments) => StartAsync(new GduScreenCase(Tree, arguments));

    private Task<GduScreens> StartAsync(GduScreenCase screenCase) => GduScreens.StartAsync(screenCase, TestContext.CancellationToken);
}
