using Snip.Fzf.Actions.Keymap;

namespace Snip.Fzf.Actions.Transform;

/// <summary><c>trigger(KEYS)</c>, measured on fzf 0.76.0 (WSL, tmux, 2026-12-21): <c>f2</c> puts 2 and <c>f3</c> puts 3.</summary>
[TestClass]
public sealed class FzfTriggerActionTests
{
    [TestMethod]
    [DataRow("f2,f3,f2", "232")]
    [DataRow("nope,f2", "")]
    [DataRow("", "")]
    [DataRow(null, "")]
    public async Task Execute_RunsWhatEachKeyIsBoundTo(string? keys, string query)
    {
        TransformHarness harness = new("--bind", "f2:put(2),f3:put(3)");

        await harness.Run("trigger", keys);

        Assert.AreEqual(query, harness.Query.Editor.Text);
    }

    // Under --print-query fzf prints the query and "a x".
    [TestMethod]
    [DataRow("f1:trigger(f2)+put(zz),f2:accept", "")]
    [DataRow("f1:trigger(f2,f3),f2:accept,f3:put(zz)+put(yy)", "zz")]
    [DataRow("f1:trigger(f2,f3)+put(n),f2:accept,f3:transform[cmd]+put(n)", "zz")]
    public async Task Execute_OfAListThatEndsTheFinder_EndsTheRound(string bindings, string query)
    {
        TransformHarness harness = new TransformHarness("--bind", bindings).Printing("put(zz)+put(yy)");

        Assert.AreEqual(FzfDispatchOutcome.Stopped, await harness.Press("f1"));
        Assert.AreEqual(query, harness.Query.Editor.Text);
    }
}
