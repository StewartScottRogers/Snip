using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The group registers left-click's default action.</summary>
[TestClass]
public sealed class FzfMouseActionGroupTests
{
    [TestMethod]
    public void BuiltIn_HasTheClickAction()
    {
        Assert.IsTrue(FzfActionRegistry.BuiltIn().TryGet("click", out IFzfAction? action));

        Assert.IsInstanceOfType<FzfClickAction>(action);
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMouseActionGroup().Register(null!));
}
