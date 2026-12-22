using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Binding;

/// <summary>The group names itself to the registry with its assembly attribute and adds exactly its own actions.</summary>
[TestClass]
public sealed class FzfBindingActionGroupTests
{
    private static readonly string[] Names = ["unbind", "rebind", "toggle-bind"];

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

        new FzfBindingActionGroup().Register(registry);

        CollectionAssert.AreEquivalent(Names, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfBindingActionGroup().Register(null!));
}
