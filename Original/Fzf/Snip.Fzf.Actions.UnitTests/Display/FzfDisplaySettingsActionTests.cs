namespace Snip.Fzf.Actions.Display;

/// <summary>
/// The wrap, multi-line, scroll and header switches. Measured with fzf 0.76.0 in WSL on 2026-12-21: wrapping by reading
/// <c>$FZF_WRAP</c> from <c>execute-silent</c> after each action, the others on the screen <c>tmux capture-pane</c> gives.
/// </summary>
[TestClass]
public sealed class FzfDisplaySettingsActionTests
{
    [TestMethod]
    [DataRow("off", "toggle-wrap toggle-wrap toggle-wrap-word toggle-wrap-word toggle-wrap-word toggle-wrap toggle-wrap", "char off word off word off char")]
    [DataRow("word", "toggle-wrap toggle-wrap toggle-wrap-word", "off char word")]
    [DataRow("char", "toggle-wrap-word toggle-wrap-word", "word off")]
    public async Task ToggleWrap_StepsAsFzfDoes(string start, string actions, string expected)
    {
        DisplayHarness harness = new();
        harness.Display.IsWrapped = start != "off";
        harness.Display.IsWrappedByWord = start == "word";
        List<string> wraps = [];

        foreach (string action in actions.Split(' '))
        {
            await harness.RunAsync(action);
            wraps.Add(harness.Display.Wrap);
        }

        Assert.AreEqual(expected, string.Join(' ', wraps));
    }

    [TestMethod]
    public async Task ToggleMultiLine_TurnsItOnAndOff()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("toggle-multi-line");
        bool once = harness.Display.IsMultiLine;
        await harness.RunAsync("toggle-multi-line");

        Assert.IsTrue(once);
        Assert.IsFalse(harness.Display.IsMultiLine);
    }

    [TestMethod]
    public async Task ToggleHscroll_TurnsItOffAndOn()
    {
        DisplayHarness harness = new();

        await harness.RunAsync("toggle-hscroll");
        bool once = harness.Display.IsHorizontallyScrolled;
        await harness.RunAsync("toggle-hscroll");

        Assert.IsFalse(once);
        Assert.IsTrue(harness.Display.IsHorizontallyScrolled);
    }

    [TestMethod]
    [DataRow("toggle-header", true, false)]
    [DataRow("toggle-header", false, true)]
    [DataRow("hide-header", true, false)]
    [DataRow("hide-header", false, false)]
    [DataRow("show-header", false, true)]
    [DataRow("show-header", true, true)]
    public async Task HeaderAction_SetsWhetherTheHeaderIsShown(string action, bool before, bool after)
    {
        DisplayHarness harness = new();
        harness.Display.IsHeaderShown = before;

        await harness.RunAsync(action);

        Assert.AreEqual(after, harness.Display.IsHeaderShown);
    }
}
