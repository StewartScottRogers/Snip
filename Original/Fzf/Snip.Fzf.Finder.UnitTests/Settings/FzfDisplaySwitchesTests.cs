using System.Text;
using Snip.Fzf.Finder.Loop;
using Snip.Fzf.Source.Commands;
using static Snip.Fzf.Finder.Settings.SettingsRun;

namespace Snip.Fzf.Finder.Settings;

[TestClass]
public sealed class FzfDisplaySwitchesTests
{
    private const string Line = "─────────────────────────────────";

    // 45 characters: the finder's 40 columns less two signs and the scroll bar hold 37.
    private static readonly string[] Long = ["aaaaaaaaa bbbbbbbbb ccccccccc ddddddddd eeeee"];

    [TestMethod]
    [DataRow("toggle-wrap", "▌ aaaaaaaaa bbbbbbbbb ccccccccc ddddddd", "▌ ↳ dd eeeee")]
    [DataRow("toggle-wrap-word", "▌ aaaaaaaaa bbbbbbbbb ccccccccc", "▌ ↳ ddddddddd eeeee")]
    public async Task ToggleWrap_ALongItem_TakesTwoRowsAndOneAgain(string action, string first, string second)
    {
        FinderRun run = Over(Long, $"--bind=ctrl-t:{action}");
        await run.SeesAsync("1/1");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync(first, second, $"  1/1 {Line}", ">");
        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync(string.Empty, "▌ aaaaaaaaa bbbbbbbbb ccccccccc ddddd··", $"  1/1 {Line}", ">");
    }

    [TestMethod]
    public async Task ToggleHscroll_ALongMatchedItem_ShowsItsStart()
    {
        FinderRun run = Over(Long, "--bind=ctrl-t:toggle-hscroll");
        await run.SeesAsync("1/1");
        run.Type("eeeee");
        await run.SeesAsync("▌ ··", "eeeee");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("▌ aaaaaaaaa");
    }

    [TestMethod]
    public async Task ToggleMultiLine_AnItemOfTwoLines_TakesOneRow()
    {
        ScriptedCandidates candidates = new ScriptedCandidates().Send(new FzfCandidateUpdate([[Encoding.UTF8.GetBytes("one\ntwo")]], false, false, null)).End();
        FinderRun run = FinderRun.With(Parts(), candidates, ["--read0", "--bind=ctrl-t:toggle-multi-line"]);
        await run.SeesAsync("one ", "two ");

        run.Press(Keys.Ctrl('t'));

        await run.SeesAsync("one␊two");
    }

    [TestMethod]
    public async Task ToggleHeader_HidesTheHeaderAndTheHeaderLines()
    {
        FinderRun run = Of("--header=top", "--header-lines=1", "--bind=ctrl-t:toggle-header,ctrl-r:show-header,ctrl-g:hide-header");
        await run.SeesAsync("alpha one", "top");

        run.Press(Keys.Ctrl('t'));
        await run.ShowsAsync("▌ beta two", $"  3/3 {Line}", ">");
        run.Press(Keys.Ctrl('r'));
        await run.ShowsAsync("▌ beta two", "  alpha one", "  top", $"  3/3 {Line}", ">");
        run.Press(Keys.Ctrl('g'));
        await run.ShowsAsync("▌ beta two", $"  3/3 {Line}", ">");
    }
}
