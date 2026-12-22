using System.Text;
using Snip.Fzf.Finder.Loop;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

[TestClass]
public sealed class FzfScreenPartTests
{
    [TestMethod]
    public async Task ClearScreen_DrawsTheWholeScreenAgain()
    {
        FinderRun run = Of();
        await run.SeesAsync("4/4", "alpha one");
        await run.Terminal.WhenReadAsync(0);
        int writes = run.Terminal.Script.Writes.Count;

        run.Press(Keys.Ctrl('l'), Keys.Ctrl('l'));
        await run.Terminal.WhenReadAsync(2);

        string written = string.Concat(run.Terminal.Script.Writes.Skip(writes).Select(write => Encoding.UTF8.GetString(write.Bytes)));
        StringAssert.Contains(written, "\u001b[J");
        StringAssert.Contains(written, "alpha one");
    }

    [TestMethod]
    public async Task Bell_RingsOnceForEachAction()
    {
        FinderRun run = Of("--bind=ctrl-t:bell+bell");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.Terminal.SeesAsync(_ => run.Terminal.Script.Writes.Any(write => write.Bytes.SequenceEqual("\a\a"u8.ToArray())));
    }

    // fzf 0.76.0 raises resize each time and shows the first screen again (measured with tmux, 2026-12-21).
    [TestMethod]
    public async Task ToggleZoom_AHeightFinder_TakesTheTerminalAndGoesBack()
    {
        FinderRun run = OnLinesFrom(2, "--height=5", "--bind=ctrl-t:toggle-zoom,resize:put(r)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.Terminal.SeesAsync(screen => screen.IsAlternateScreenActive && screen.Frame.RowText(9).TrimEnd() == "> r");

        run.Press(Keys.Ctrl('t'));
        await run.Terminal.SeesAsync(screen => !screen.IsAlternateScreenActive && screen.Frame.ToString().Contains("> rr", StringComparison.Ordinal));
    }

    [TestMethod]
    public async Task ToggleZoom_AFullScreenFinder_DoesNothing()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-zoom+change-prompt(p )");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("p ", "4/4");
        Assert.IsTrue(run.Terminal.Read(screen => screen.IsAlternateScreenActive));
    }
}
