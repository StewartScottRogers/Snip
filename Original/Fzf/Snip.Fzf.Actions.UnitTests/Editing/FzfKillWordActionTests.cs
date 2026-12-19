using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-word</c> (alt-d) kills forward to the end of the next word (measured: <c>ab cd ef</c>, alt-b alt-b, then <c>kill-word</c> leaves <c>ab  ef</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfKillWordActionTests
{
    [TestMethod]
    public async Task Execute_KillsToTheEndOfTheNextWord()
    {
        EditingHarness harness = new("ab cd ef", arguments: ["--bind", "ctrl-x:kill-word"]);

        await harness.Press("alt-b", "alt-b", "ctrl-x");

        Assert.AreEqual("ab | ef", harness.Shown);
        Assert.AreEqual("cd", harness.Query.Editor.KillBuffer);
        Assert.AreEqual("change:ab  ef", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_AtTheEnd_DoesNothing()
    {
        EditingHarness harness = new("ab");

        await harness.Press("alt-d");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
