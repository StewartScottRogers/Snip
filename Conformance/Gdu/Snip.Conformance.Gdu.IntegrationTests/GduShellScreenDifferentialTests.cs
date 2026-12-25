using System.Runtime.Versioning;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Presses b in the pinned gdu 6.0.0 and in <c>snip disk</c> in Windows pseudo-terminals, with <see cref="StandInShell"/> as the shell of
/// both, and compares its arguments, directory and streams and the screens before and after it (ADR-0312).
/// </summary>
/// <remarks>The key o is not compared on Windows: it starts Explorer, which opens a window.</remarks>
[TestClass]
[TestCategory("Integration")]
[DoNotParallelize]
[OSCondition(OperatingSystems.Windows)]
[SupportedOSPlatform("windows")]
public sealed class GduShellScreenDifferentialTests
{
    private const string Typed = "typed & %PATH% 'here'";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("with a space")]
    [DataRow("it's & echo ran & %COMSPEC% ^ $(x) ;!")]
    [DataRow("-h")]
    public async Task Shell_OddDirectoryName_StartsAsGduStartsIt(string name)
    {
        FixtureTreeBuilder tree = new FixtureTreeBuilder()
            .AddFileOfSize($"t/{name}/marker.inside", 20_000, new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc))
            .AddFileOfSize("t/marker.root", 1_000, new DateTime(2024, 1, 3, 3, 4, 5, DateTimeKind.Utc));
        await using GduScreens screens = await GduScreens.StartAsync(
            new GduScreenCase(tree, "t") { HasStandInShell = true, Configuration = GduScreenCase.OnlyLaunchingTurnedOn },
            TestContext.CancellationToken);

        await screens.ShowAsync("marker.root");
        await screens.PressAsync("enter", "marker.inside");

        // Only once in a session: the prompt of an earlier shell would still be on the screen it comes back to.
        (string Upstream, string Snip) inside = await screens.RunShellAsync(Typed, "marker.inside");
        await screens.QuitAsync("q");

        Assert.AreEqual(StandInShell.RecordOf(Path.Combine(screens.TreePath, "t", name), Typed), inside.Upstream, "gdu");
        Assert.AreEqual(inside.Upstream, inside.Snip, "snip");
    }
}
