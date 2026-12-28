using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Opens and leaves collapsed rows (<c>--collapse-path</c>) and goes above the scanned root (<c>browse-parent-dirs</c>) in the
/// terminal UIs of <c>snip disk</c> and the pinned gdu 6.0.0 side by side, comparing their screens as
/// <see cref="GduScreenDifferentialTests"/> does.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduCollapsedScreenDifferentialTests
{
    private const string BrowsesParents = "browse-parent-dirs: true\n" + GduScreenCase.KeysTurnedOff;

    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/big.bin", 300_000)
        .AddFileOfSize("t/x/y/z/deep.txt", 70_000)
        .AddFileOfSize("t/x/y/z/other.txt", 3_000)
        .AddFileOfSize("t/lone/a/b/end.json", 9_000)
        .AddFileOfSize("s/one/two/three.txt", 5_000);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task CollapsedRow_OpenedLeftMarkedAndIgnored_LooksAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--collapse-path", "t") { Size = new TerminalSize(Columns: 110, Rows: 16) });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("x\\y\\z"), "the collapsed row selected");
        await screens.PressAsync("i", "Name:");
        await screens.PressAsync("i", GduScreenText.Lacks("Name:"), "no box");
        await screens.PressAsync("enter", "deep.txt");
        await screens.PressAsync("i", "Name:");
        await screens.PressAsync("i", GduScreenText.Lacks("Name:"), "no box");
        await screens.PressAsync("left", "big.bin");
        await screens.PressAsync("right", "deep.txt");
        await screens.PressAsync("enter", "big.bin");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressAsync("n", "Sorting by: name asc");
        await screens.PressInTurnAsync(GduScreenText.Contains("Sorting by: name asc"), "the listing", "down", "I", "I", "I");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("lone\\a\\b")]
    [DataRow("one\\two")]
    public async Task CollapsedRoots_OpenedAndLeft_LookAsGdu(string label)
    {
        string root = label.StartsWith("lone", StringComparison.Ordinal) ? "t" : "s";
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--collapse-path", root) { Size = new TerminalSize(Columns: 100, Rows: 14) });
        await screens.ShowAsync(label);
        await screens.PressUntilAsync("g", "down", GduScreenText.Selects(label), "the chain selected");
        string file = root == "t" ? "end.json" : "three.txt";
        await screens.PressAsync("right", file);
        await screens.PressAsync("h", GduScreenText.Lacks(file), "the chain's start");
        await screens.QuitAsync("q");
    }

    /// <summary>With no directory above holding more than one item, leaving goes up one directory at a time.</summary>
    [TestMethod]
    public async Task ChainUnderALoneRoot_Left_GoesUpOneDirectoryAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--collapse-path", "t/lone") { Size = new TerminalSize(Columns: 100, Rows: 14) });
        await screens.ShowAsync("a\\b");
        await screens.PressAsync("right", "end.json");
        await screens.PressAsync("h", GduScreenText.Lacks("end.json"), "the directory above");
        await screens.PressAsync("h", "a\\b");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task SeveralRoots_WithCollapsedPaths_LookAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--collapse-path", "t/lone", "s") { Size = new TerminalSize(Columns: 160, Rows: 14) });
        await screens.ShowAsync("Total disk usage");
        await screens.PressAsync("enter", "end.json");
        await screens.PressAsync("left", GduScreenText.Lacks("end.json"), "the roots");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Root_LeftUpwards_ScansTheDirectoryAboveAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t/x") { Configuration = BrowsesParents });
        await screens.ShowAsync("/y");
        await screens.PressAsync("left", "big.bin");
        await screens.PressUntilAsync("g", "down", GduScreenText.Selects("/x"), "/x selected");
        await screens.PressAsync("enter", "/y");
        await screens.PressAsync("h", "big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Root_LeftUpwardsWithAMarkAndAnIgnoredRow_KeepsThemAsGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "--collapse-path", "t/x/y") { Configuration = BrowsesParents, Size = new TerminalSize(Columns: 110, Rows: 14) });
        await screens.ShowAsync("/z");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressAsync("left", "/y\\z");
        await screens.QuitAsync("q");
    }

    private Task<GduScreens> StartAsync(GduScreenCase screenCase) => GduScreens.StartAsync(screenCase, TestContext.CancellationToken);
}
