using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>kill-subword</c> kills forward to a camel hump. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfKillSubwordActionTests
{
    [TestMethod]
    public async Task Execute_KillsForwardToACamelHump()
    {
        EditingHarness harness = new("fooBar", cursor: 0, "--bind", "ctrl-x:kill-subword");

        await harness.Press("ctrl-x");

        Assert.AreEqual("|Bar", harness.Shown);
        Assert.AreEqual("foo", harness.Query.Editor.KillBuffer);
    }
}
