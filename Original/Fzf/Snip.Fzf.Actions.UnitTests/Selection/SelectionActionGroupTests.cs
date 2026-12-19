using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Selection;

/// <summary>The group names itself to the registry with its assembly attribute and adds every action of BL-372.</summary>
[TestClass]
public sealed class SelectionActionGroupTests
{
    private static readonly string[] Names =
    [
        "accept", "accept-non-empty", "accept-or-print-query", "abort", "cancel", "close", "ignore", "select", "deselect",
        "toggle", FzfInternalActionNames.MultiToggleDown, FzfInternalActionNames.MultiToggleUp, "toggle-down", "toggle-up",
        "toggle-in", "toggle-out", "select-all", "deselect-all", "toggle-all", "clear-selection", "clear-multi", "exclude",
        "exclude-multi", "toggle-sort", "enable-search", "disable-search", "toggle-search", "toggle-input", "hide-input",
        "show-input", "toggle-track", "toggle-track-current", "track-current", "track", "untrack-current",
    ];

    [TestMethod]
    public void BuiltIn_HasEverySelectionAction()
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

        foreach (string name in Names)
        {
            Assert.IsTrue(registry.TryGet(name, out IFzfAction? action), name);
            Assert.AreEqual(name, action.Name);
        }
    }

    [TestMethod]
    public void Register_AddsExactlyTheSelectionActions()
    {
        FzfActionRegistry registry = new();

        new SelectionActionGroup().Register(registry);

        CollectionAssert.AreEquivalent(Names, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new SelectionActionGroup().Register(null!));
}
