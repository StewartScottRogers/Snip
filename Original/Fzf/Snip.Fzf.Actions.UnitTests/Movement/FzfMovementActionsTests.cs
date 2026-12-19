using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Actions.Movement;

/// <summary>The movement group registers every cursor, scroll and jump action of fzf 0.76.0's action table, aliases included.</summary>
[TestClass]
public sealed class FzfMovementActionsTests
{
    private static readonly string[] MovementNames =
    [
        "up", "down", "up-match", "down-match", "first", "top", "best", "last", "pos", "page-up", "page-down",
        "half-page-up", "half-page-down", "offset-up", "offset-down", "offset-middle", "prev-selected", "up-selected",
        "next-selected", "down-selected", "jump", "jump-accept",
    ];

    [TestMethod]
    public void BuiltIn_FindsEveryMovementAction()
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

        foreach (string name in MovementNames)
        {
            Assert.IsTrue(registry.TryGet(name, out IFzfAction? action), name);
            Assert.AreEqual(name, action.Name);
        }
    }

    [TestMethod]
    public void Register_AddsOnlyTheMovementActions()
    {
        FzfActionRegistry registry = new();

        new FzfMovementActions().Register(registry);

        CollectionAssert.AreEquivalent(MovementNames, registry.Names.ToArray());
    }

    [TestMethod]
    public void Register_RefusesNoRegistry() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfMovementActions().Register(null!));

    [TestMethod]
    public async Task Execute_WithoutAContext_Throws()
    {
        FzfActionRegistry registry = new();
        new FzfMovementActions().Register(registry);

        foreach (string name in MovementNames)
        {
            Assert.IsTrue(registry.TryGet(name, out IFzfAction? action));
            await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await action.ExecuteAsync(null!, new FzfBoundAction(name, "1", FzfActionArgumentForm.Delimited), CancellationToken.None), name);
        }
    }

    [TestMethod]
    public async Task Position_WithoutABoundAction_Throws() =>
        await Assert.ThrowsExactlyAsync<ArgumentNullException>(async () => await new FzfPositionAction().ExecuteAsync(new MovementHarness().Context, null!, CancellationToken.None));

    [TestMethod]
    public void Settings_DefaultToFzfsDefaults()
    {
        FzfMovementSettings settings = new();

        Assert.IsFalse(settings.Cycle);
        Assert.AreEqual(FzfLayout.Default, settings.Layout);
        Assert.IsFalse(settings.ListsTopDown);
        Assert.AreEqual(3, settings.ScrollOff);
        Assert.StartsWith("asdfghjkl", settings.JumpLabels);
    }
}
