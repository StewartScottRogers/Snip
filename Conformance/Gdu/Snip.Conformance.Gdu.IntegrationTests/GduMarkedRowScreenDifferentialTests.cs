using System.Globalization;
using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Marks items in the terminal UIs of <c>snip disk</c> and the pinned gdu 6.0.0 side by side and compares their screens as
/// <see cref="GduScreenDifferentialTests"/> does: the count in the footer, the column of the marks and the colour of the marked rows.
/// </summary>
/// <remarks>Not compared: a rescan, after which gdu counts marks no row has (ADR-0316), and opening a filter, after which it still draws marks it has dropped (ADR-0318).</remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduMarkedRowScreenDifferentialTests
{
    private const string Colours = "style: {marked: {text-color: black, background-color: orange}, footer: {text-color: white, background-color: \"#112233\", number-color: yellow}}\n" + GduScreenCase.KeysTurnedOff;

    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/big.bin", 300_000)
        .AddFileOfSize("t/a/one.txt", 70_000)
        .AddFileOfSize("t/a/b/two.json", 5_000)
        .AddFileOfSize("t/日本語の名前.txt", 9_000)
        .AddFileOfSize("t/c/x.yaml", 1_000)
        .AddFileOfSize("t/" + new string('n', 90), 100);

    private static readonly Func<ScreenFrame, bool> Marked = GduScreenText.Contains("Selected items: ");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(110, GduScreenCase.KeysTurnedOff)]
    [DataRow(110, GduScreenCase.KeysTurnedOff, "--no-color")]
    [DataRow(110, GduScreenCase.KeysTurnedOff, "-C", "-M", "--no-unicode")]
    [DataRow(140, GduScreenCase.KeysTurnedOff)]
    [DataRow(48, GduScreenCase.KeysTurnedOff)]
    [DataRow(40, GduScreenCase.KeysTurnedOff, "--no-color")]
    [DataRow(110, Colours)]
    [DataRow(110, Colours, "--no-color")]
    public async Task Mark_SelectIgnoreAndUnmark_LooksAsGdu(int columns, string configuration, params string[] options)
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, [.. options, "t"]) { Size = new TerminalSize(columns, Rows: 14), Configuration = configuration });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressAsync("space", "Selected items: 2 ");
        await screens.PressAsync("space", "Selected items: 3 ");
        await screens.PressInTurnAsync(Marked, "marked items", "up", "up", "I", "c", "m", "c", "m", "up", "I", "I", "down");
        await screens.PressInTurnAsync(GduScreenText.Contains("Selected items: 3 "), "three marked", "home");
        await screens.PressAsync("space", "Selected items: 2 ");
        await screens.PressInTurnAsync(GduScreenText.Contains("Selected items: 2 "), "two marked", "end");
        await screens.PressAsync("space", "Selected items: 3 ");
        await screens.PressAsync("n", GduScreenText.Lacks("Selected items"), "nothing marked");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    [DataRow("--no-color")]
    [DataRow("-c")]
    public async Task Mark_InADirectory_IsGoneOutsideItAsInGdu(string option)
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, option, "t") { Size = new TerminalSize(Columns: 110, Rows: 14) });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressAsync("enter", "one.txt");
        await screens.PressInTurnAsync(GduScreenText.Contains("one.txt"), "nothing marked on the row above", "space");
        await screens.PressAsync("down", GduScreenText.Selects("one.txt"), "one.txt selected");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressAsync("left", "big.bin");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Mark_UnderANameFilter_IsCountedAfterItsLineAsInGdu()
    {
        await using GduScreens screens = await StartAsync(new GduScreenCase(Tree, "t") { Size = new TerminalSize(Columns: 130, Rows: 14) });
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("/", "Name: ");
        await screens.PressAsync("n", GduScreenText.Lacks("/c"), "only the names with an n");
        await screens.PressInTurnAsync(GduScreenText.Contains("Name: n"), "the filter", "enter");
        await screens.PressAsync("space", "Selected items: 1 ");
        await screens.PressInTurnAsync(Marked, "marked items", "/");
        await screens.PressAsync("n", GduScreenText.Lacks("Selected items"), "nothing marked");
        await screens.QuitAsync("ctrl-c");
    }

    [TestMethod]
    [DataRow("--no-color")]
    [DataRow("-c")]
    public async Task Mark_InAListingLongerThanTheScreen_ScrollsAsGdu(string option)
    {
        FixtureTreeBuilder tree = new();
        foreach (int number in Enumerable.Range(1, 30))
        {
            tree.AddFileOfSize(string.Create(CultureInfo.InvariantCulture, $"t/file{number:00}{new string('x', number)}"), 10_000 + (number * 100));
        }

        await using GduScreens screens = await StartAsync(new GduScreenCase(tree, option, "t") { Size = new TerminalSize(Columns: 90, Rows: 12) });
        await screens.ShowAsync("file30");
        foreach (int count in Enumerable.Range(1, 12))
        {
            await screens.PressAsync("space", string.Create(CultureInfo.InvariantCulture, $"Selected items: {count} "));
        }

        await screens.PressInTurnAsync(Marked, "marked items", "up", "up", "page-up", "page-down", "page-down", "G");
        await screens.PressAsync("space", "Selected items: 13 ");
        await screens.PressAsync("space", "Selected items: 12 ");
        await screens.PressInTurnAsync(Marked, "marked items", "g", "down", "I");
        await screens.QuitAsync("q");
    }

    private Task<GduScreens> StartAsync(GduScreenCase screenCase) => GduScreens.StartAsync(screenCase, TestContext.CancellationToken);
}
