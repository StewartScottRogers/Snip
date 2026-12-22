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
}
