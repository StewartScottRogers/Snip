using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>change-query(...)</c> replaces the query, the cursor at its end (measured: <c>an</c>, ctrl-a, <c>change-query(ch)</c>, <c>x</c> prints <c>chx</c>; <c>change-query(an)</c> on <c>an</c> logs no change). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfChangeQueryActionTests
{
    [TestMethod]
    public async Task Execute_ReplacesTheQuery_WithTheCursorAtTheEnd()
    {
        EditingHarness harness = new("an", cursor: 0, "--bind", "ctrl-x:change-query(ch)");

        await harness.Press("ctrl-x", "x");

        Assert.AreEqual("chx|", harness.Shown);
        Assert.AreEqual("change:ch|change:chx", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_WithTheSameText_RaisesNoChange()
    {
        EditingHarness harness = new("an", arguments: ["--bind", "ctrl-x:change-query(an)"]);

        await harness.Press("ctrl-x");

        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_WithoutAnArgument_EmptiesTheQuery()
    {
        EditingHarness harness = new("an");

        await harness.Run("change-query");

        Assert.AreEqual("|", harness.Shown);
    }
}
