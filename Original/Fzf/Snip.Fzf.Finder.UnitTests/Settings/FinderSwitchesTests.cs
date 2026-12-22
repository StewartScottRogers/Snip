using Snip.Fzf.Finder.Loop;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

/// <summary>The settings actions change that the finder's loop itself holds. The screens are fzf 0.76.0's, measured under tmux (40x10) on 2026-12-22.</summary>
[TestClass]
public sealed class FinderSwitchesTests
{
    [TestMethod]
    public async Task ChangeMulti_LimitsTheMarksAndZeroDropsThem()
    {
        FinderRun run = Of("--bind=ctrl-t:change-multi(2),ctrl-g:change-multi(0)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  4/4 (0/2) ───────────────────────────");
        run.Press(Keys.Tab);
        await run.SeesAsync("▌┃alpha one", "  4/4 (1/2) ───────────────────────────");
        run.Press(Keys.Ctrl('g'));
        await run.SeesAsync("▌ alpha one", "  4/4 ─────────────────────────────────");
    }

    [TestMethod]
    public async Task ToggleInput_TakesThePromptAndTheCounterAway()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-input");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ delta four", "▌ gamma three", "▌ beta two", "▌ alpha one");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ alpha one", "  4/4 ─────────────────────────────────", ">");
    }

    [TestMethod]
    public async Task ToggleSearchAndToggleSort_KeepTheInputOrderWhileOff()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-search,ctrl-r:toggle-sort");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        run.Type("e");
        await run.ShowsAsync("▌ delta four", "▌ gamma three", "▌ beta two", "▌ alpha one", "  4/4 +S ──────────────────────────────", "> e");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ gamma three", "▌ delta four", "▌ alpha one", "▌ beta two", "  4/4 +S ──────────────────────────────", "> e");
        run.Press(Keys.Ctrl('r'));
        await run.ShowsAsync("▌ delta four", "▌ gamma three", "▌ beta two", "▌ alpha one", "  4/4 -S ──────────────────────────────", "> e");
    }

    [TestMethod]
    public async Task ToggleTrack_KeepsTheCursorOnItsItem()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-track");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  4/4 +T ──────────────────────────────");
        run.Type("e");

        await run.ShowsAsync("▌ gamma three", "▌ delta four", "▌ alpha one", "▌ beta two", "  4/4 +T ──────────────────────────────", "> e");
        await run.SeesCurrentAsync("alpha one");
    }
}
