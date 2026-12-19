using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>forward-word</c> moves past the end of the word after the cursor. Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfForwardWordActionTests
{
    [TestMethod]
    public async Task Execute_MovesPastTheEndOfTheNextWord()
    {
        EditingHarness harness = new("ab cd", cursor: 0);

        await harness.Press("alt-f");
        Assert.AreEqual("ab| cd", harness.Shown);

        await harness.Press("alt-f");
        Assert.AreEqual("ab cd|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
