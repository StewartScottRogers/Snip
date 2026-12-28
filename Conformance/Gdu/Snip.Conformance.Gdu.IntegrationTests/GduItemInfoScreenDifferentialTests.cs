using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// The box <c>i</c> shows about the selected item, in <c>snip disk</c> and the pinned gdu 6.0.0 side by side, compared as
/// <see cref="GduScreenDifferentialTests"/> compares screens.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduItemInfoScreenDifferentialTests
{
    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/big.bin", 300_000, Day(20))
        .AddFileOfSize("t/a/one.txt", 70_000, Day(12))
        .AddFileOfSize("t/a/b/two.json", 5_000, Day(14))
        .AddFileOfSize("t/[red] a name long enough to be wrapped over two lines of the box.txt", 1_000, Day(8));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("--no-unicode")]
    [DataRow("--no-color")]
    [DataRow("--si")]
    public async Task ItemInfo_OfAFileAndADirectory_LooksAsGdu(string option)
    {
        await using GduScreens screens = await StartAsync(option, "t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("i", "Item info");
        await screens.PressAsync("down", "Type: Directory");
        await screens.PressAsync("j", "Name: [red]");
        await screens.PressAsync("k", "Type: Directory");
        await screens.PressAsync("i", GduScreenText.Lacks("Item info"), "no box");
        await screens.PressAsync("i", "Type: Directory");
        await screens.PressAsync("esc", GduScreenText.Lacks("Item info"), "no box");
        await screens.PressAsync("i", "Type: Directory");
        await screens.PressAsync("q", GduScreenText.Lacks("Item info"), "no box");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task ItemInfo_KeysPressedWhileItIsShown_ActAsInGdu()
    {
        await using GduScreens screens = await StartAsync("t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("down", GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("i", "Type: Directory");

        // None of these changes what is shown.
        await screens.PressInTurnAsync(GduScreenText.Contains("Type: Directory"), "the box of /a", "?", "G", "end", "page-down", "enter", "g", "home");

        // The box keeps what it showed while the listing opens the directory behind it, and follows with the next key.
        await screens.PressAsync("l", "one.txt");
        // On the /.. row the box is about the directory above.
        await screens.PressAsync("x", "Name: t");
        await screens.PressAsync("j", "Name: one.txt");
        await screens.PressAsync("k", "Name: t");
        await screens.PressAsync("i", GduScreenText.Lacks("Item info"), "no box");
        await screens.QuitAsync("ctrl-c");
    }

    [TestMethod]
    public async Task ItemInfo_InATerminalLowerThanTheBox_LooksAsGdu()
    {
        await using GduScreens screens = await GduScreens.StartAsync(
            new GduScreenCase(Tree, "t") { Size = new TerminalSize(Columns: 70, Rows: 9) }, TestContext.CancellationToken);
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("i", "pe: File");
        await screens.QuitAsync("ctrl-c");
    }

    private static DateTimeOffset Day(int day) => new(2024, 1, day, 12, 0, 0, TimeSpan.Zero);

    private Task<GduScreens> StartAsync(params string[] arguments) =>
        GduScreens.StartAsync(new GduScreenCase(Tree, arguments), TestContext.CancellationToken);
}
