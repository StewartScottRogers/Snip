using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>print-query</c> ends the finder printing the query and skips the rest of the list (measured: <c>an</c> then <c>print-query+change-query(zz)</c> prints <c>an</c> and exits 0). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfPrintQueryActionTests
{
    [TestMethod]
    public async Task Execute_RequestsPrintingTheQuery_AndStopsTheRound()
    {
        EditingHarness harness = new("an", arguments: ["--bind", "ctrl-x:print-query+change-query(zz)"]);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("ctrl-x"));

        Assert.AreEqual(1, harness.Query.PrintQueryRequests);
        Assert.AreEqual("an", harness.Query.Editor.Text);
        Assert.IsEmpty(harness.Log);
    }
}
