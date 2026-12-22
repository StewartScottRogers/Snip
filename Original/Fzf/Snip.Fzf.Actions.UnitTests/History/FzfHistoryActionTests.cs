using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.History;

/// <summary>
/// Walking the history. Measured with fzf 0.76.0 under <c>script</c> in WSL on 2026-12-21 over a <c>--history</c> file
/// of <c>one</c>, <c>two(tab)q</c> and <c>three</c>, reading <c>$FZF_QUERY</c> after each action.
/// </summary>
[TestClass]
public sealed class FzfHistoryActionTests
{
    private const string Back = "prev-history";
    private const string Forward = "next-history";

    [TestMethod]
    [DataRow("ty", "three|two q|one|one|two q|three|ty|ty", DisplayName = "a typed query comes back at the end")]
    [DataRow("", "three|two q|one|one|two q|three||", DisplayName = "without a typed query the end is empty")]
    public async Task HistoryActions_StopAtBothEnds(string typed, string expected)
    {
        FakeQueryService query = new(typed);
        FzfActionContext context = Context(query, new FakeHistory("one", "two\tq", "three"));
        List<string> queries = [];

        foreach (string name in new[] { Back, Back, Back, Back, Forward, Forward, Forward, Forward })
        {
            await RunAsync(context, name);
            queries.Add(query.Editor.Text);
        }

        Assert.AreEqual(expected, string.Join('|', queries));
    }

    /// <summary>Measured: back to <c>three</c>, <c>Z</c>, back, forward gives <c>threeZ</c>, then forward an empty query.</summary>
    [TestMethod]
    public async Task HistoryActions_KeepAnEntryEditedOnTheWay()
    {
        FakeQueryService query = new(string.Empty);
        FzfActionContext context = Context(query, new FakeHistory("one", "two\tq", "three"));

        await RunAsync(context, Back);
        query.Editor.Put("Z");
        await RunAsync(context, Back);
        await RunAsync(context, Forward);
        string edited = query.Editor.Text;
        await RunAsync(context, Forward);

        Assert.AreEqual("threeZ", edited);
        Assert.AreEqual(string.Empty, query.Editor.Text);
    }

    /// <summary>Measured: <c>prev-history+put(!)</c> gives <c>three!</c>.</summary>
    [TestMethod]
    [DataRow("prev-history")]
    [DataRow("previous-history")]
    public async Task PreviousHistory_PutsTheCursorAtTheEnd(string name)
    {
        FakeQueryService query = new(string.Empty);

        await RunAsync(Context(query, new FakeHistory("three")), name);

        Assert.AreEqual("three", query.Editor.TextBeforeCursor);
    }

    [TestMethod]
    [DataRow(Back)]
    [DataRow(Forward)]
    public async Task HistoryAction_WithoutHistory_LeavesTheQueryAndCursor(string name)
    {
        FakeQueryService query = new("abc");
        query.Editor.MoveCursorTo(1);

        await RunAsync(Context(query, new FakeHistory(null)), name);

        Assert.AreEqual("abc", query.Editor.Text);
        Assert.AreEqual(1, query.Editor.Cursor);
    }

    private static FzfActionContext Context(FakeQueryService query, FakeHistory history)
    {
        FzfActionContext context = new();
        context.Provide<IFzfQueryService>(query);
        context.Provide<IFzfHistoryService>(history);
        return context;
    }

    private static async Task RunAsync(FzfActionContext context, string name)
    {
        Assert.IsTrue(FzfActionRegistry.BuiltIn().TryGet(name, out IFzfAction? action), name);
        Assert.AreEqual(FzfActionResult.Continue, await action.ExecuteAsync(context, new FzfBoundAction(name, null, FzfActionArgumentForm.None), CancellationToken.None));
    }
}
