using System.Runtime.Versioning;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Shows exports whose sizes add up to more than an int64 holds, or to less than nothing, in the terminal UIs of <c>snip disk</c> and the
/// pinned gdu 6.0.0 side by side, and compares their screens as <see cref="GduScreenDifferentialTests"/> does.
/// </summary>
/// <remarks>Not compared: sizes that add up to exactly 0, on which gdu ends with an error of Go's.</remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduExtremeSizeScreenDifferentialTests
{
    private const string AllBars = "style: {show-bar-percentage: true, show-item-count-bar: true}\n" + GduScreenCase.KeysTurnedOff;

    // Wide enough for the names, which a bar of a part below nothing pushes to the right.
    private static readonly TerminalSize Wide = new(Columns: 600, Rows: 24);

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("9e18", "8.9e18", "-C")]
    [DataRow("9e18", "8.9e18", "-C", "--no-unicode")]
    [DataRow("9e18", "8.9e18", "-C", "--si", "-B")]
    [DataRow("9223372036854775807", "1", "-C")]
    [DataRow("9223372036854774784", "-9e18", "-C")]
    [DataRow("5000", "-6000", "-C")]
    [DataRow("0", "0", "-C")]
    public async Task Listing_ExtremeSizes_LooksAsGdu(string first, string second, params string[] options)
    {
        string export = $$"""
            [1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":1704164645},
            [{"name":"/exported"},
            {"name":"first","asize":{{first}},"dsize":{{first}}},
            {"name":"second","asize":{{second}},"dsize":{{second}}},
            {"name":"fifth","asize":4096000},
            [{"name":"third","gdu_asize":7,"gdu_dsize":7,"items":9e18}],
            [{"name":"fourth","gdu_asize":6,"gdu_dsize":6,"items":8.9e18}]]]
            """;
        FixtureTreeBuilder tree = new FixtureTreeBuilder().AddFile("export.json", export);
        await using GduScreens screens = await GduScreens.StartAsync(
            new GduScreenCase(tree, [.. options, "-f", "export.json"]) { Size = Wide, Configuration = AllBars }, TestContext.CancellationToken);
        await screens.ShowAsync("Sorting by: size desc");
        await screens.PressAsync("s", "Sorting by: size asc");
        await screens.PressAsync("C", "Sorting by: itemCount asc");
        await screens.PressAsync("n", "Sorting by: name asc");
        await screens.PressAsync("I", GduScreenText.Selects("first"), "the next row selected");
        await screens.PressAsync("a", ShowsApparentSizes, "apparent sizes");
        await screens.QuitAsync("q");
    }

    /// <summary>gdu draws no bar where the whole is nothing, for item counts alone.</summary>
    [TestMethod]
    public async Task Listing_ItemCountsThatAddUpToNothing_LooksAsGdu()
    {
        const string Export = """[1,2,{"progname":"gdu"},[{"name":"/exported"},[{"name":"none","gdu_asize":1,"gdu_dsize":1,"items":0}],{"name":"file","asize":5,"dsize":5}]]""";
        FixtureTreeBuilder tree = new FixtureTreeBuilder().AddFile("export.json", Export);
        await using GduScreens screens = await GduScreens.StartAsync(
            new GduScreenCase(tree, "-C", "-f", "export.json") { Configuration = AllBars }, TestContext.CancellationToken);
        await screens.ShowAsync("Sorting by: size desc");
        await screens.QuitAsync("q");
    }

    // The fifth file takes no space on the disk.
    private static bool ShowsApparentSizes(ScreenFrame screen) =>
        Enumerable.Range(0, screen.Size.Rows).Select(screen.RowText).Any(row => row.Contains("fifth", StringComparison.Ordinal) && !row.Contains(" 0 B ", StringComparison.Ordinal));
}
