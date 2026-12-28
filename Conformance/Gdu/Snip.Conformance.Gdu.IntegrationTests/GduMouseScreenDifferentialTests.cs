using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Sends the same reports of the mouse to <c>snip disk --mouse</c> and the pinned gdu 6.0.0 in Windows pseudo-terminals and
/// compares their screens after each, as <see cref="GduScreenDifferentialTests"/> does for keys. Deleting, viewing and
/// starting programs are turned off.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduMouseScreenDifferentialTests
{
    private const int HeaderRow = 0;
    private const int FirstRow = 2;
    private const int SecondRow = 3;
    private const int ThirdRow = 4;
    private const int BlankRow = 12;
    private const int FooterRow = 23;

    private static readonly FixtureTreeBuilder Tree = new FixtureTreeBuilder()
        .AddFileOfSize("t/big.bin", 300_000, new DateTimeOffset(2024, 1, 20, 12, 0, 0, TimeSpan.Zero))
        .AddFileOfSize("t/a/one.txt", 70_000, new DateTimeOffset(2024, 1, 12, 12, 0, 0, TimeSpan.Zero))
        .AddFileOfSize("t/a/b/two.json", 5_000, new DateTimeOffset(2024, 1, 14, 12, 0, 0, TimeSpan.Zero))
        .AddFileOfSize("t/c/x.yaml", 1_000, new DateTimeOffset(2024, 1, 8, 12, 0, 0, TimeSpan.Zero));

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    public async Task Mouse_ClicksAndWheel_SelectAsGdu()
    {
        await using GduScreens screens = await StartAsync("--mouse", "t");
        await screens.ShowAsync("big.bin");
        await screens.SendMouseAsync(MouseInput.Click(5, SecondRow), GduScreenText.Selects("/a"), "/a selected");
        await screens.SendMouseAsync(MouseInput.Click(75, ThirdRow), GduScreenText.Selects("/c"), "/c selected");
        await screens.SendMouseAsync(MouseInput.RightClick(5, FirstRow), GduScreenText.Selects("/c"), "/c still selected");
        await screens.SendMouseAsync(MouseInput.Click(5, BlankRow), GduScreenText.Selects("big.bin"), "big.bin selected");
        await screens.SendMouseAsync(MouseInput.WheelDown(5, HeaderRow), GduScreenText.Selects("/a"), "/a selected");
        await screens.SendMouseAsync(MouseInput.WheelDown(5, BlankRow), GduScreenText.Selects("/c"), "/c selected");
        await screens.SendMouseAsync(MouseInput.WheelDown(5, FooterRow), GduScreenText.Selects("/c"), "/c still selected");
        await screens.SendMouseAsync(MouseInput.WheelUp(5, FooterRow), GduScreenText.Selects("/a"), "/a selected");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Mouse_DoubleClicks_OpenAsGdu()
    {
        await using GduScreens screens = await StartAsync("--mouse", "t");
        await screens.ShowAsync("big.bin");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, FirstRow), GduScreenText.Contains("Viewing files is disabled!"), "the refusal");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, SecondRow), GduScreenText.Contains("one.txt"), "/a listed");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, FirstRow), GduScreenText.Contains("big.bin"), "t listed");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, FooterRow), GduScreenText.Contains("one.txt"), "/a listed");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, BlankRow), GduScreenText.Contains("big.bin"), "t listed");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Mouse_OnABar_TakesTheMovesFromTheTableAsGdu()
    {
        await using GduScreens screens = await StartAsync("--mouse", "t");
        await screens.ShowAsync("big.bin");
        await screens.SendMouseAsync(MouseInput.Click(5, HeaderRow), GduScreenText.Selects("big.bin"), "big.bin selected");
        await screens.PressInTurnAsync(GduScreenText.Selects("big.bin"), "big.bin still selected", "down", "j", "G", "enter");
        await screens.PressAsync("n", "Sorting by: name");
        await screens.SendMouseAsync(MouseInput.Click(5, FirstRow), GduScreenText.Selects("/a"), "/a selected");
        await screens.PressAsync("j", GduScreenText.Selects("big.bin"), "big.bin selected");
        await screens.QuitAsync("q");
    }

    [TestMethod]
    public async Task Mouse_WhileAFilterIsTyped_LeavesTheKeysToWhatWasClickedAsGdu()
    {
        await using GduScreens screens = await StartAsync("--mouse", "t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("/", "Name:");
        await screens.SendMouseAsync(MouseInput.Click(5, SecondRow), GduScreenText.Selects("/a"), "/a selected");
        await screens.PressInTurnAsync(GduScreenText.Selects("/c"), "/c selected, nothing typed", "j", "q", "i");
        await screens.SendMouseAsync(MouseInput.Click(8, FooterRow), GduScreenText.Contains("Name:"), "the line");
        await screens.PressAsync("i", GduScreenText.Lacks("/c"), "what has an i");
        await screens.SendMouseAsync(MouseInput.Click(60, FooterRow), GduScreenText.Contains("Name: i"), "the line");
        await screens.PressInTurnAsync(GduScreenText.Contains("Name: i "), "nothing typed", "g", "n");
        await screens.QuitAsync("ctrl-c");
    }

    [TestMethod]
    public async Task Mouse_OverTheHelp_DoesNothingAsGdu()
    {
        await using GduScreens screens = await StartAsync("--mouse", "t");
        await screens.ShowAsync("big.bin");
        await screens.PressAsync("?", "Move cursor up/down");
        await screens.SendMouseAsync(MouseInput.DoubleClick(5, SecondRow), GduScreenText.Contains("Move cursor up/down"), "the help");
        await screens.SendMouseAsync(MouseInput.WheelDown(40, BlankRow), GduScreenText.Contains("Move cursor up/down"), "the help");
        await screens.PressAsync("esc", GduScreenText.Selects("big.bin"), "big.bin still selected");
        await screens.QuitAsync("q");
    }

    private Task<GduScreens> StartAsync(params string[] arguments) => GduScreens.StartAsync(new GduScreenCase(Tree, arguments), TestContext.CancellationToken);
}
