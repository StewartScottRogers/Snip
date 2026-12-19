using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-kill-subword</c> kills back to a camel hump; on an empty query it raises <c>backward-eof</c> (measured). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardKillSubwordActionTests
{
    [TestMethod]
    public async Task Execute_KillsBackToACamelHump()
    {
        EditingHarness harness = new("fooBar", arguments: ["--bind", "ctrl-x:backward-kill-subword"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual("foo|", harness.Shown);
        Assert.AreEqual("Bar", harness.Query.Editor.KillBuffer);
    }

    [TestMethod]
    public async Task Execute_OnAnEmptyQuery_RaisesBackwardEof()
    {
        EditingHarness harness = new(arguments: ["--bind", "ctrl-x:backward-kill-subword"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual("eof", harness.LogText);
    }
}
