using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>end-of-line</c> moves the cursor to the end of the query. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfEndOfLineActionTests
{
    [TestMethod]
    public async Task Execute_MovesToTheEnd_WithoutAChange()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("ctrl-e");

        Assert.AreEqual("ab|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
