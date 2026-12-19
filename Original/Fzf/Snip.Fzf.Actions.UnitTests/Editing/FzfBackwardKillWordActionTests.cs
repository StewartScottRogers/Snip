using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-kill-word</c> (alt-Backspace) kills the word before the cursor; on an empty query it raises <c>backward-eof</c> (measured). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardKillWordActionTests
{
    [TestMethod]
    public async Task Execute_KillsTheWordBeforeTheCursor_IntoTheKillBuffer()
    {
        EditingHarness harness = new("ab cd");

        await harness.Press("alt-backspace");

        Assert.AreEqual("ab |", harness.Shown);
        Assert.AreEqual("cd", harness.Query.Editor.KillBuffer);
        Assert.AreEqual("change:ab ", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesBackwardEof()
    {
        EditingHarness harness = new();

        await harness.Press("alt-backspace");

        Assert.AreEqual("eof", harness.LogText);
    }
}
