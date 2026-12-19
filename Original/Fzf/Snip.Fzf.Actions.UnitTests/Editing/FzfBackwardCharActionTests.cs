using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-char</c> moves the cursor one rune left and changes nothing (measured: <c>an</c>, Left Left Right, Enter prints <c>an</c> and logs no change for the moves). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardCharActionTests
{
    [TestMethod]
    public async Task Execute_MovesOneRuneLeft_WithoutAChange()
    {
        EditingHarness harness = new("ab");

        await harness.Press("ctrl-b");

        Assert.AreEqual("a|b", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheStart_StaysThere()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("left");

        Assert.AreEqual("|ab", harness.Shown);
    }
}
