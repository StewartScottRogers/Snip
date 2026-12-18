using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>forward-char</c> moves the cursor one rune right and changes nothing. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfForwardCharActionTests
{
    [TestMethod]
    public async Task Execute_MovesOneRuneRight_WithoutAChange()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("ctrl-f");

        Assert.AreEqual("a|b", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheEnd_StaysThere()
    {
        EditingHarness harness = new("ab");

        await harness.Press("right");

        Assert.AreEqual("ab|", harness.Shown);
    }
}
