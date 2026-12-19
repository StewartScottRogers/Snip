using System.Text;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>fzf's <c>search(...)</c> searches its text in place of the query until the query changes, even under <c>--disabled</c>, and leaves the query as it was (measured: with <c>--disabled</c>, <c>search(ch)</c> lists <c>cherry</c> and prints an empty query, logging no change; <c>search(ch)+put(a)</c> lists <c>apple</c>, <c>put(a)+search(ch)</c> lists <c>cherry</c>; without it, <c>an</c>, <c>search(ch)</c>, Left still lists <c>cherry</c>, and Backspace lists <c>apple</c>). Measured on fzf 0.76.0 (Linux, WSL, under <c>script</c>, input <c>apple</c>, <c>banana</c>, <c>cherry</c>, 2026-12-18), <c>change</c> and <c>backward-eof</c> logged with <c>execute-silent</c>, the query read with <c>--print-query</c>.</summary>
[TestClass]
public sealed class FzfSearchActionTests
{
    [TestMethod]
    public async Task Execute_SearchesItsText_EvenWithSearchingOff_WithoutChangingTheQuery()
    {
        EditingHarness harness = new(arguments: ["--bind", "ctrl-x:search(ch)"]);

        await harness.Press("ctrl-x");

        Assert.AreEqual(new FzfSearchQuery("ch", SearchPaused: false), harness.Query.SearchInput.Read(searchDisabled: true));
        Assert.AreEqual("|", harness.Shown);
        Assert.IsEmpty(harness.Log);
    }

    [TestMethod]
    public async Task Execute_ThenAMove_KeepsTheSearch_ThenAnEdit_DropsIt()
    {
        EditingHarness harness = new("an", arguments: ["--bind", "ctrl-x:search(ch)"]);

        await harness.Press("ctrl-x", "left");
        Assert.AreEqual("ch", harness.Query.SearchInput.OverrideText);

        await harness.Press("backspace");
        Assert.AreEqual(new FzfSearchQuery("n", SearchPaused: false), harness.Query.SearchInput.Read(searchDisabled: false));
    }

    [TestMethod]
    public async Task Execute_BeforeAnEditInTheSameList_IsDropped_AfterOne_IsKept()
    {
        EditingHarness harness = new(arguments: ["--bind", "ctrl-x:search(ch)+put(a),ctrl-y:put(a)+search(ch)"]);

        await harness.Press("ctrl-x");
        Assert.IsNull(harness.Query.SearchInput.OverrideText);

        await harness.Press("ctrl-y");
        Assert.AreEqual("ch", harness.Query.SearchInput.OverrideText);
    }

    [TestMethod]
    public async Task Execute_ThenClearQuery_UnderDisabled_LeavesTheMatcherOnItsLastSearch()
    {
        EditingHarness harness = new("an", arguments: ["--bind", "ctrl-x:search(ch),ctrl-y:clear-query"]);

        await harness.Press("ctrl-x", "ctrl-y");

        Assert.AreEqual(new FzfSearchQuery(string.Empty, SearchPaused: true), harness.Query.SearchInput.Read(searchDisabled: true));
        Assert.AreEqual("change:", harness.LogText);
    }

    [TestMethod]
    public async Task Execute_WithoutAnArgument_SearchesNothing()
    {
        EditingHarness harness = new("an");

        await harness.Run("search");

        Assert.AreEqual(string.Empty, harness.Query.SearchInput.OverrideText);
    }
}
