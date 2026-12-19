using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Editing;

/// <summary>
/// The query-editing group registers every editing action of fzf 0.76.0 by its <c>--bind</c> names, aliases included
/// (<c>line-discard</c>, <c>word-rubout</c>, as fzf's <c>parseActionList</c> accepts them), and no
/// <c>transpose-chars</c>, which fzf 0.76.0 refuses (measured: <c>unknown action: transpose-chars</c>, exit 2).
/// </summary>
[TestClass]
public sealed class FzfEditingActionGroupTests
{
    private static readonly string[] EditingActionNames =
    [
        "backward-char", "forward-char", "backward-word", "forward-word", "backward-subword", "forward-subword",
        "beginning-of-line", "end-of-line", "backward-delete-char", "backward-delete-char/eof", "delete-char",
        "delete-char/eof", "backward-kill-word", "backward-kill-subword", "kill-word", "kill-subword", "kill-line",
        "unix-line-discard", "line-discard", "unix-word-rubout", "word-rubout", "yank", "clear-query", "put",
        "change-query", "replace-query", "print-query", "search",
    ];

    [TestMethod]
    public void Register_AddsEveryQueryEditingAction_UnderItsBindName()
    {
        FzfActionRegistry registry = new();

        new FzfEditingActionGroup().Register(registry);

        CollectionAssert.AreEquivalent(EditingActionNames, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_AddsNoTransposeChars_WhichFzfRefuses()
    {
        FzfActionRegistry registry = new();

        new FzfEditingActionGroup().Register(registry);

        Assert.IsFalse(registry.TryGet("transpose-chars", out _));
    }

    [TestMethod]
    public void BuiltIn_FindsTheGroup_ThroughItsAssemblyAttribute()
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

        foreach (string name in EditingActionNames)
        {
            Assert.Contains(name, registry.Names);
        }
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfEditingActionGroup().Register(null!));
}
