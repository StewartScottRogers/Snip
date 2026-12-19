using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>replace-query</c> puts the current item's text in the query (measured: <c>an</c> becomes <c>banana</c>, and Left then <c>X</c> gives <c>bananXa</c>; <c>zz</c>, matching nothing, stays). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfReplaceQueryActionTests
{
    [TestMethod]
    public async Task Execute_ReplacesTheQueryWithTheCurrentItem_TheCursorAtTheEnd()
    {
        EditingHarness harness = new("an", arguments: ["--bind", "ctrl-x:replace-query"]);
        harness.Query.CurrentItemText = "banana";

        await harness.Press("ctrl-x", "left", "X");

        Assert.AreEqual("bananX|a", harness.Shown);
        Assert.AreEqual("change:banana|change:bananXa", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_WithNoCurrentItem_DoesNothing()
    {
        EditingHarness harness = new("zz", arguments: ["--bind", "ctrl-x:replace-query"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual("zz|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }
}
