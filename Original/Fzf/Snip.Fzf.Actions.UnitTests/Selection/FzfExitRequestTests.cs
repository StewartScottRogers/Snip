using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Actions.Selection;

// The lines fzf 0.76.0 prints before the items, measured under script in WSL on 2026-12-18 (input "a b c"):
// --expect=ctrl-x then Enter prints an empty line then a; ctrl-x prints ctrl-x then a; with --print-query and "b" it
// prints b, ctrl-x, b; "zzz" then ctrl-x prints ctrl-x alone, exit 1; Esc prints nothing, exit 130.
[TestClass]
public sealed class FzfExitRequestTests
{
    [TestMethod]
    public void LinesBeforeItems_PrintQueryThenExpect_QueryFirstThenTheKey()
    {
        FzfExitRequest request = Accepted("b", "ctrl-x");

        CollectionAssert.AreEqual(new[] { "b", "ctrl-x" }, request.LinesBeforeItems(printQuery: true, expectsKeys: true).ToArray());
    }

    [TestMethod]
    public void LinesBeforeItems_ExpectWhenAnActionAccepted_AnEmptyKeyLine()
    {
        FzfExitRequest request = Accepted(string.Empty, pressedKey: null);

        CollectionAssert.AreEqual(new[] { string.Empty }, request.LinesBeforeItems(printQuery: false, expectsKeys: true).ToArray());
    }

    [TestMethod]
    public void LinesBeforeItems_NeitherOption_Nothing()
    {
        FzfExitRequest request = Accepted("b", "ctrl-x");

        Assert.IsEmpty(request.LinesBeforeItems(printQuery: false, expectsKeys: false));
    }

    [TestMethod]
    public void LinesBeforeItems_NoMatchByAnExpectKey_TheKeyAndExitOne()
    {
        FzfExitRequest request = FzfExitRequest.Accept(new FzfSelection(new FzfSelectionSettings()), "zzz", "ctrl-x");

        Assert.AreEqual(FzfExitKind.NoMatch, request.Kind);
        Assert.AreEqual(1, request.ExitCode);
        CollectionAssert.AreEqual(new[] { "ctrl-x" }, request.LinesBeforeItems(printQuery: false, expectsKeys: true).ToArray());
    }

    [TestMethod]
    public void Abort_PrintsNothing_ExitCode130()
    {
        Assert.AreEqual(FzfExitKind.Aborted, FzfExitRequest.Abort.Kind);
        Assert.AreEqual(130, FzfExitRequest.Abort.ExitCode);
        Assert.IsEmpty(FzfExitRequest.Abort.Items);
        Assert.IsEmpty(FzfExitRequest.Abort.LinesBeforeItems(printQuery: true, expectsKeys: true));
    }

    [TestMethod]
    public void Accept_KeepsTheExpectKeySpelling()
    {
        SelectionHarness harness = new("a|b|c");

        FzfExitRequest request = FzfExitRequest.Accept(harness.Selection, string.Empty, "RETURN");

        Assert.AreEqual("RETURN", request.PressedKey);
        Assert.AreEqual("a", request.Items.Single().OriginalText);
    }

    [TestMethod]
    public void Accept_RefusesNoSelectionOrQuery()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfExitRequest.Accept(null!, string.Empty));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfExitRequest.Accept(new FzfSelection(new FzfSelectionSettings()), null!));
    }

    [TestMethod]
    public void PrintQuery_RefusesNoQuery() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfExitRequest.PrintQuery(null!));

    private static FzfExitRequest Accepted(string query, string? pressedKey) =>
        FzfExitRequest.Accept(new SelectionHarness("a|b|c").Selection, query, pressedKey);
}
