namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// fzf 0.76.0's default keymap (<c>defaultKeymap</c> in <c>src/terminal.go</c>). Measured on the pinned fzf 0.76.0
/// (Linux, WSL, under <c>script</c> at 40 by 10, input <c>a</c>, <c>b</c>, <c>c</c>, 2026-12-18): Enter prints
/// <c>a</c>; <c>ctrl-k</c>, <c>ctrl-p</c>, Up and <c>alt-up</c> then Enter print <c>b</c>; <c>ctrl-k ctrl-k ctrl-j</c>
/// then Enter prints <c>b</c>; <c>ctrl-c</c>, <c>ctrl-g</c>, <c>ctrl-q</c> and Esc exit 130; Tab without
/// <c>--multi</c> marks nothing and moves nothing (Enter prints <c>a</c>), so the keymap is the same with and
/// without <c>--multi</c> and the difference is the action's. <c>--no-mouse</c> changes what the terminal reports,
/// not the keymap.
/// </summary>
[TestClass]
public sealed class FzfDefaultKeymapTests
{
    [TestMethod]
    [DataRow("ctrl-a", "beginning-of-line")]
    [DataRow("ctrl-b", "backward-char")]
    [DataRow("ctrl-c", "abort")]
    [DataRow("ctrl-g", "abort")]
    [DataRow("ctrl-q", "abort")]
    [DataRow("esc", "abort")]
    [DataRow("ctrl-d", "delete-char/eof")]
    [DataRow("ctrl-e", "end-of-line")]
    [DataRow("ctrl-f", "forward-char")]
    [DataRow("backspace", "backward-delete-char")]
    [DataRow("ctrl-backspace", "backward-delete-char")]
    [DataRow("tab", "multi-toggle-down")]
    [DataRow("shift-tab", "multi-toggle-up")]
    [DataRow("ctrl-j", "down")]
    [DataRow("ctrl-k", "up")]
    [DataRow("ctrl-l", "clear-screen")]
    [DataRow("enter", "accept")]
    [DataRow("ctrl-n", "down-match")]
    [DataRow("ctrl-p", "up-match")]
    [DataRow("alt-down", "down-match")]
    [DataRow("alt-up", "up-match")]
    [DataRow("ctrl-u", "unix-line-discard")]
    [DataRow("ctrl-w", "unix-word-rubout")]
    [DataRow("ctrl-y", "yank")]
    [DataRow("ctrl-z", "sigstop")]
    [DataRow("ctrl-/", "toggle-wrap-word")]
    [DataRow("alt-/", "toggle-wrap-word")]
    [DataRow("alt-z", "toggle-zoom")]
    [DataRow("alt-b", "backward-word")]
    [DataRow("shift-left", "backward-word")]
    [DataRow("alt-left", "backward-word")]
    [DataRow("alt-f", "forward-word")]
    [DataRow("shift-right", "forward-word")]
    [DataRow("alt-right", "forward-word")]
    [DataRow("alt-d", "kill-word")]
    [DataRow("alt-backspace", "backward-kill-word")]
    [DataRow("up", "up")]
    [DataRow("down", "down")]
    [DataRow("left", "backward-char")]
    [DataRow("right", "forward-char")]
    [DataRow("home", "beginning-of-line")]
    [DataRow("end", "end-of-line")]
    [DataRow("delete", "delete-char")]
    [DataRow("page-up", "page-up")]
    [DataRow("page-down", "page-down")]
    [DataRow("shift-up", "preview-up")]
    [DataRow("shift-down", "preview-down")]
    [DataRow("left-click", "click")]
    [DataRow("right-click", "toggle")]
    [DataRow("shift-left-click", "toggle")]
    [DataRow("shift-right-click", "toggle")]
    [DataRow("scroll-up", "up")]
    [DataRow("scroll-down", "down")]
    [DataRow("shift-scroll-up", "toggle+up")]
    [DataRow("shift-scroll-down", "toggle+down")]
    [DataRow("preview-scroll-up", "preview-up")]
    [DataRow("preview-scroll-down", "preview-down")]
    [DataRow("double-click", "accept")]
    public void DefaultKeymap_BindsEachKeyOfFzfsTable(string key, string actions) =>
        Assert.AreEqual(actions, KeymapFixture.Names(KeymapFixture.Build(), key));

    [TestMethod]
    public void DefaultKeymap_HasExactlyFzfsKeys()
    {
        FzfKeymap keymap = KeymapFixture.Build();

        Assert.HasCount(58, keymap.Triggers);
        Assert.IsEmpty(keymap.Expect);
        Assert.IsEmpty(keymap.TimerIntervals);
    }

    [TestMethod]
    public void DefaultKeymap_OnWindows_LeavesCtrlZUnbound()
    {
        FzfKeymap keymap = FzfKeymap.Build(KeymapFixture.Bindings(), KeymapFixture.Unix with { IsWindows = true });

        Assert.IsFalse(keymap.IsBound(KeymapFixture.Key("ctrl-z")));
        Assert.HasCount(57, keymap.Triggers);
    }

    [TestMethod]
    public void DefaultKeymap_BindsNoEventAndNoPlainCharacter()
    {
        FzfKeymap keymap = KeymapFixture.Build();

        Assert.IsFalse(keymap.IsBound(FzfTriggerEvents.Start));
        Assert.IsFalse(keymap.IsBound(FzfTriggerEvents.Change));
        Assert.IsFalse(keymap.IsBound(KeymapFixture.Key("a")));
        Assert.IsEmpty(keymap.ActionsFor(KeymapFixture.Key("a")));
    }
}
