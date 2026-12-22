using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Display;

/// <summary>The group names itself to the registry with its assembly attribute and adds exactly its own actions.</summary>
[TestClass]
public sealed class FzfDisplayActionGroupTests
{
    private static readonly string[] Names = [
        "toggle-wrap", "toggle-wrap-word", "toggle-multi-line", "toggle-hscroll", "toggle-header", "show-header", "hide-header",
        "toggle-raw", "enable-raw", "disable-raw", "clear-screen", "toggle-zoom", "bell", "print",
    ];

    [TestMethod]
    public void BuiltIn_HasEveryActionOfTheGroup()
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

        foreach (string name in Names)
        {
            Assert.IsTrue(registry.TryGet(name, out IFzfAction? action), name);
            Assert.AreEqual(name, action.Name);
        }
    }

    [TestMethod]
    public void Register_AddsExactlyTheGroupsActions()
    {
        FzfActionRegistry registry = new();

        new FzfDisplayActionGroup().Register(registry);

        CollectionAssert.AreEquivalent(Names, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfDisplayActionGroup().Register(null!));

    /// <summary>Names the pinned fzf 0.76.0 refuses with <c>unknown action</c> and exit code 2 (measured 2026-12-21), so no handler exists.</summary>
    [TestMethod]
    [DataRow("toggle-header-first")]
    [DataRow("show-footer")]
    [DataRow("hide-footer")]
    [DataRow("toggle-footer")]
    [DataRow("toggle-ignore-case")]
    [DataRow("change-border")]
    [DataRow("redraw")]
    [DataRow("refresh")]
    public void BuiltIn_HasNoActionFzfDoesNotHave(string name) => Assert.IsFalse(FzfActionRegistry.BuiltIn().TryGet(name, out _));
}
