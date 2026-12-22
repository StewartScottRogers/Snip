using Snip.Fzf.Actions.Transform;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Finder.Preview;
using Snip.Fzf.Process.Running;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

// The screens are fzf 0.76.0's, measured under tmux (40x10) on 2026-12-21.
[TestClass]
public sealed class FzfRunTimeSettingsTests
{
    private const string Line = "─────────────────────────────────";

    [TestMethod]
    public async Task ChangePromptGhostAndPointer_AreDrawn()
    {
        FinderRun run = Of("--bind=ctrl-t:change-prompt(p: )+change-ghost(boo)+change-pointer(>>)");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.ShowsAsync("   delta four", "   gamma three", "   beta two", ">> alpha one", $"  4/4 {Line}", "p: boo");
        run.Type("x");
        await run.ShowsAsync($"  0/4 {Line}", "p: x");
    }

    [TestMethod]
    public async Task ChangeHeaderAndFooter_MoveTheList()
    {
        FinderRun run = Of("--header-lines=1", "--bind=ctrl-t:change-header(one\ntwo),ctrl-r:change-header(x),ctrl-g:change-header(),ctrl-f:change-footer(foot)");
        await run.SeesAsync("3/3");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ beta two", "  alpha one", "  one", "  two", $"  3/3 {Line}", ">");
        run.Press(Keys.Ctrl('r'));
        await run.ShowsAsync("▌ beta two", "  alpha one", "  x", $"  3/3 {Line}", ">");
        run.Press(Keys.Ctrl('g'));
        await run.ShowsAsync("▌ beta two", "  alpha one", $"  3/3 {Line}", ">");
        run.Press(Keys.Ctrl('f'));
        await run.Terminal.SeesAsync(screen => screen.Frame.RowText(0).TrimEnd() == "  foot" && screen.Frame.RowText(1) == new string('─', 40));
    }

    [TestMethod]
    public async Task ChangeLabels_AreDrawnOnTheBorders()
    {
        FinderRun run = Of(
            "--style=full",
            "--border",
            "--header=h",
            "--footer=f",
            "--bind=ctrl-t:change-border-label( B )+change-list-label( L )+change-input-label( I )+change-header-label( H )+change-footer-label( T )");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        // Ten rows leave the list none, so its label is not on the screen.
        await run.SeesAsync(
            "╭───────────────── B ──────────────────╮",
            "│ ╭─────────────── T ────────────────╮ │",
            "│ ╭─────────────── H ────────────────╮ │",
            "│ ╭─────────────── I ────────────────╮ │");
    }

    [TestMethod]
    public async Task ChangeListLabel_IsDrawnOnTheListBorder()
    {
        FinderRun run = Of("--list-border", "--bind=ctrl-t:change-list-label( L )");
        await run.SeesAsync("4/4");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("─ L ─");
    }

    [TestMethod]
    public async Task ChangePreviewLabel_IsDrawnOnThePreviewsBorder()
    {
        // Measured on 60 columns.
        PreviewRun run = new(
            new ScriptedProcessRunner().Respond(FzfProcessResult.Exited(0, "p\n")),
            "--preview=echo p",
            "--preview-label= old ",
            "--bind=ctrl-t:change-preview-label( new ),ctrl-r:change-preview-label()");
        await run.SeesAsync("╭─────────── old ────────────╮", "│ p                          │");

        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("╭─────────── new ────────────╮", "│ p                          │");
        run.Press(Keys.Ctrl('r'));
        await run.SeesAsync("╭────────────────────────────╮", "│ p                          │");
    }

    [TestMethod]
    public async Task ChangeHeaderLines_SplitsTheListAgainAndKeepsTheCursorOnItsItem()
    {
        FinderRun run = Of("--multi", "--bind=ctrl-t:change-header-lines(1),ctrl-r:change-header-lines(3),ctrl-g:change-header-lines(0)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Up, Keys.Up);
        await run.SeesCurrentAsync("gamma three");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ delta four", "▌ gamma three", "▌ beta two", "  alpha one", "  3/3 (0) ─────────────────────────────", ">");
        await run.SeesCurrentAsync("gamma three");
        run.Press(Keys.Ctrl('r'));
        await run.ShowsAsync("▌ delta four", "  gamma three", "  beta two", "  alpha one", "  1/1 (0) ─────────────────────────────", ">");
        run.Press(Keys.Ctrl('g'));
        await run.ShowsAsync("▌ delta four", "▌ gamma three", "▌ beta two", "▌ alpha one", "  4/4 (0) ─────────────────────────────", ">");
    }

    [TestMethod]
    public async Task ChangeNth_MatchesOnOtherFields()
    {
        FinderRun run = Of("--bind=ctrl-t:change-nth(2|1|)");
        await run.SeesAsync("4/4");
        run.Type("e");
        await run.SeesAsync("> e");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ gamma three", "▌ alpha one", $"  2/4 {Line}", "> e");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ delta four", "▌ beta two", $"  2/4 {Line}", "> e");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ gamma three", "▌ delta four", "▌ alpha one", "▌ beta two", $"  4/4 {Line}", "> e");
    }

    [TestMethod]
    public async Task ChangeWithNth_MatchesWhatIsShownAndDropsMarksOnTheRest()
    {
        FinderRun run = Of("--multi", "--with-nth=1..", "--bind=ctrl-t:change-with-nth(2|1|)");
        await run.SeesAsync("4/4");
        run.Press(Keys.Tab);
        await run.SeesAsync("(1)");
        run.Type("o");
        await run.SeesAsync("3/4 (1)");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ four", "▌ two", "▌┃one", "  3/4 (1) ─────────────────────────────", "> o");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("  0/4 (0) ─────────────────────────────", "> o");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ delta four", "▌ beta two", "▌ alpha one", "  3/4 (0) ─────────────────────────────", "> o");
    }

    [TestMethod]
    public async Task ChangeWithNth_ToATemplate_PrintsTheRecord()
    {
        FinderRun run = Of("--with-nth=1", "--bind=ctrl-t:change-with-nth({2}-{1})");
        await run.SeesAsync("4/4");
        run.Press(Keys.Ctrl('t'));
        await run.SeesAsync("two-beta");

        run.Press(Keys.Enter);

        Assert.AreEqual(0, await run.EndsAsync());
        Assert.AreEqual("alpha one\n", run.Output);
    }

    [TestMethod]
    public async Task ChangeHeaderLines_WithNoMatch_KeepsNoCursor()
    {
        FinderRun run = Of("--bind=ctrl-t:change-header-lines(1)");
        await run.SeesAsync("4/4");
        run.Type("x");
        await run.SeesAsync("0/4");

        run.Press(Keys.Ctrl('t'));

        await run.ShowsAsync("  alpha one", $"  0/3 {Line}", "> x");
    }

    [TestMethod]
    public async Task Texts_AreTheOptionsUntilTheyAreSet()
    {
        RecordingPart recorder = new();
        string[] arguments =
        [
            "--prompt=p", "--ghost=g", "--pointer=>", "--header=h", "--footer=f", "--border", "--border-label=b", "--list-border", "--list-label=l",
            "--input-border", "--input-label=i", "--header-border", "--header-label=hl", "--footer-label=fl", "--nth=1..", "--with-nth=1..", "--info-command=",
        ];
        FinderRun run = FinderRun.With([.. Parts(), recorder], Lines, arguments);
        await run.SeesAsync("4/4");

        IFzfSettingsService settings = recorder.Session.Services.Get<IFzfSettingsService>();

        Assert.AreEqual(
            "p g > h f b l i hl fl .. .. 1.. 1..",
            string.Join(
                ' ',
                settings.Prompt,
                settings.Ghost,
                settings.Pointer,
                settings.Header[0],
                settings.Footer[0],
                settings.BorderLabel,
                settings.ListLabel,
                settings.InputLabel,
                settings.HeaderLabel,
                settings.FooterLabel,
                settings.Nth,
                settings.InitialNth,
                settings.WithNth,
                settings.InitialWithNth));
        Assert.AreEqual(string.Empty, settings.InfoCommand);
    }
}
