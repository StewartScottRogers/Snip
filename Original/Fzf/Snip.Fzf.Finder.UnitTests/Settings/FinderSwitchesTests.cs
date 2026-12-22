using Snip.Fzf.Finder.Execution;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Preview;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

/// <summary>The switches actions change besides the settings of <see cref="FzfRunTimeSettings"/>: marks, raw mode, tracking, the query, the keys and the preview. The screens are fzf 0.76.0's, measured under tmux (40x10) on 2026-12-22.</summary>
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

    [TestMethod]
    public async Task ToggleAllUpDownInAndOut_MoveTheMarks()
    {
        FinderRun run = Of("--multi", "--bind=ctrl-t:toggle-all,ctrl-r:toggle-up,ctrl-g:toggle-down,ctrl-o:toggle-in,ctrl-x:toggle-out");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌┃delta four", "▌┃gamma three", "▌┃beta two", "▌┃alpha one", "  4/4 (4) ─────────────────────────────", ">");
        run.Press(Keys.Ctrl('r'));
        await run.ShowsAsync("▌┃delta four", "▌┃gamma three", "▌┃beta two", "▌ alpha one", "  4/4 (3) ─────────────────────────────", ">");
        run.Press(Keys.Ctrl('g'));
        await run.ShowsAsync("▌┃delta four", "▌┃gamma three", "▌ beta two", "▌ alpha one", "  4/4 (2) ─────────────────────────────", ">");
        run.Press(Keys.Ctrl('o'));
        await run.ShowsAsync("▌┃delta four", "▌┃gamma three", "▌ beta two", "▌┃alpha one", "  4/4 (3) ─────────────────────────────", ">");
        run.Press(Keys.Ctrl('x'));
        await run.ShowsAsync("▌┃delta four", "▌┃gamma three", "▌ beta two", "▌ alpha one", "  4/4 (2) ─────────────────────────────", ">");
    }

    [TestMethod]
    public async Task ToggleRaw_ShowsTheItemsThatDoNotMatchToo()
    {
        FinderRun run = Of("--query=eta", "--bind=ctrl-t:toggle-raw");
        await run.ShowsAsync("▌ delta four", "▌ beta two", "  2/4 ─────────────────────────────────", "> eta");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▖ delta four", "▖ gamma three", "▌ beta two", "▖ alpha one", "  2/4 ─────────────────────────────────", "> eta");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ delta four", "▌ beta two", "  2/4 ─────────────────────────────────", "> eta");
    }

    [TestMethod]
    public async Task ToggleTrackCurrent_ShowsItOnTheCounter()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-track-current");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  4/4 +t ──────────────────────────────");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  4/4 ─────────────────────────────────");
    }

    [TestMethod]
    public async Task ChangeQuery_SearchesForIt()
    {
        FinderRun run = Of("--bind=ctrl-t:change-query(two)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.ShowsAsync("▌ beta two", "  1/4 ─────────────────────────────────", "> two");
    }

    [TestMethod]
    public async Task ToggleBind_TakesTheKeysActionsAwayAndGivesThemBack()
    {
        FinderRun run = Of("--bind=ctrl-t:toggle-bind(ctrl-r),ctrl-r:change-prompt(r>)+change-query(one)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'), Keys.Ctrl('r'), Keys.Of('g'));
        await run.ShowsAsync("▌ gamma three", "  1/4 ─────────────────────────────────", "> g");
        run.Press(Keys.Ctrl('t'), Keys.Ctrl('r'));
        await run.ShowsAsync("▌ alpha one", "  1/4 ─────────────────────────────────", "r>one");
    }

    [TestMethod]
    public async Task PreviewSwitches_ChangeThePreviewAndItsWindow()
    {
        // Measured on 60 columns.
        CommandScript commands = new() { OnRun = (command, _) => command == "say" ? CommandScript.Printing("one two three four five six seven", "2") : CommandScript.Printing("new") };
        PreviewRun run = new(
            commands,
            "--preview=say",
            "--bind=ctrl-t:toggle-preview,ctrl-r:toggle-preview-wrap,ctrl-g:toggle-preview-wrap-word,ctrl-o:change-preview(other),ctrl-x:change-preview-window(up,2)");
        await run.SeesAsync("│ one two three four five si │", "│ 2                          │");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("  4/4 ─────────────────────────────────────────────────────");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("│ one two three four five si │", "│ 2                          │");
        run.Press(Keys.Ctrl('r'));
        await run.SeesAsync("│ one two three four five si │", "│ ↳ x seven                  │");
        run.Press(Keys.Ctrl('r'));
        await run.SeesNoAsync("↳");
        run.Press(Keys.Ctrl('g'));
        await run.SeesAsync("│ one two three four five    │", "│ ↳ six seven                │");
        run.Press(Keys.Ctrl('o'));
        await run.SeesAsync("│ new                        │");
        run.Press(Keys.Ctrl('x'));
        await run.SeesAsync("╭──────────────────────────────────────────────────────────╮", "│ new                                                      │");
    }
}
