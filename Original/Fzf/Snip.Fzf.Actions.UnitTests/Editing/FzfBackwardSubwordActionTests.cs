using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-subword</c> also stops where a lower-case letter meets an upper-case one. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardSubwordActionTests
{
    [TestMethod]
    public async Task Execute_StopsAtACamelHump()
    {
        EditingHarness harness = new("fooBar", arguments: ["--bind", "ctrl-x:backward-subword"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual("foo|Bar", harness.Shown);
    }
}
