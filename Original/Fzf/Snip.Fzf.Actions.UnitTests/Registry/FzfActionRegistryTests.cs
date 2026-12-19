using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Registry;

/// <summary>
/// Action groups are found by reflection over an assembly's <see cref="FzfActionGroupAttribute{TGroup}"/>
/// attributes (ADR-0161), so each group adds its own file and no shared list exists.
/// </summary>
[TestClass]
public sealed class FzfActionRegistryTests
{
    [TestMethod]
    public async Task Discover_FindsTheFakeGroupOfThisAssembly_AndTheDispatcherRunsItsAction()
    {
        FzfActionRegistry registry = FzfActionRegistry.Discover(typeof(ProbeActionGroup).Assembly);
        Assert.Contains(ProbeActionGroup.ActionName, registry.Names);

        FzfActionContext context = new();
        context.Provide<IFzfDispatchState>(new FakeDispatchState());
        FzfActionDispatcher dispatcher = new(KeymapFixture.Build(), registry, context);
        FzfBoundAction probe = new(ProbeActionGroup.ActionName, "discovered-by-reflection", FzfActionArgumentForm.Delimited);

        Assert.AreEqual(FzfActionResult.Continue, await dispatcher.RunAsync([probe], CancellationToken.None));
        Assert.Contains("discovered-by-reflection", ProbeActionGroup.Calls);
    }

    [TestMethod]
    public void BuiltIn_DiscoversThisLibrarysGroups_WithoutNamingTheTestGroup()
    {
        FzfActionRegistry registry = FzfActionRegistry.BuiltIn();

        Assert.DoesNotContain(ProbeActionGroup.ActionName, registry.Names);
    }

    [TestMethod]
    public void Discover_RefusesNoAssembly() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfActionRegistry.Discover(null!));

    [TestMethod]
    public void Add_RefusesASecondActionOfTheSameName()
    {
        FzfActionRegistry registry = new();
        registry.Add(new ScriptedAction("up", (_, _) => FzfActionResult.Continue));

        InvalidOperationException error = Assert.ThrowsExactly<InvalidOperationException>(
            () => registry.Add(new ScriptedAction("up", (_, _) => FzfActionResult.Continue)));

        Assert.AreEqual("The fzf action 'up' is registered twice.", error.Message);
    }

    [TestMethod]
    public void Add_RefusesNoAction() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfActionRegistry().Add(null!));

    [TestMethod]
    public void TryGet_FindsOnlyARegisteredName()
    {
        FzfActionRegistry registry = new();
        ScriptedAction up = new("up", (_, _) => FzfActionResult.Continue);
        registry.Add(up);

        Assert.IsTrue(registry.TryGet("up", out IFzfAction? found));
        Assert.AreSame(up, found);
        Assert.IsFalse(registry.TryGet("down", out _));
    }
}
