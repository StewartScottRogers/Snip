using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Commands;

/// <summary>The group adds the six command actions.</summary>
[TestClass]
public sealed class FzfCommandActionGroupTests
{
    [TestMethod]
    public void Register_AddsExactlyTheCommandActions()
    {
        FzfActionRegistry registry = new();

        new FzfCommandActionGroup().Register(registry);

        string[] expected = ["execute", "execute-silent", "execute-multi", "become", "reload", "reload-sync"];
        CollectionAssert.AreEquivalent(expected, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_NoRegistry_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfCommandActionGroup().Register(null!));
}
