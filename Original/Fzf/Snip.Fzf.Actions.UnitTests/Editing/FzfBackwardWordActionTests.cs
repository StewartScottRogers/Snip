using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>backward-word</c> moves to the start of the word before the cursor (measured: <c>ab cd ef</c>, alt-b alt-b, then <c>kill-word</c> leaves <c>ab  ef</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfBackwardWordActionTests
{
    [TestMethod]
    public async Task Execute_MovesToTheStartOfEachWordBefore()
    {
        EditingHarness harness = new("ab cd ef");

        await harness.Press("alt-b", "alt-b");

        Assert.AreEqual("ab |cd ef", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_AtTheStart_StaysThere()
    {
        EditingHarness harness = new("ab", cursor: 0);

        await harness.Press("shift-left");

        Assert.AreEqual("|ab", harness.Shown);
    }
}
