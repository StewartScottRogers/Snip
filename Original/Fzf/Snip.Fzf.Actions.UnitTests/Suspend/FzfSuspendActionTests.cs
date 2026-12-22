using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Suspend;

/// <summary>
/// Measured with fzf 0.76.0 in an interactive bash under <c>script</c> (WSL, 2026-12-21): <c>ctrl-z</c> stops fzf, and after
/// <c>fg</c> it draws itself again with the same query and accepts as before.
/// </summary>
[TestClass]
public sealed class FzfSuspendActionTests
{
    private readonly FakeSuspension suspension = new();
    private readonly FzfActionContext context = new();

    public FzfSuspendActionTests()
    {
        context.Provide<IFzfSuspension>(suspension);
        context.Provide<IFzfDispatchState>(new FakeDispatchState());
    }

    [TestMethod]
    public async Task ExecuteAsync_FromTheBuiltInRegistry_SuspendsOnceAndStopsTheList()
    {
        Assert.IsTrue(FzfActionRegistry.BuiltIn().TryGet("sigstop", out IFzfAction? action));

        FzfActionResult result = await action.ExecuteAsync(context, FzfDefaultKeymap.Plain(action.Name), CancellationToken.None);

        Assert.AreEqual(FzfActionResult.Stop, result);
        Assert.AreEqual(1, suspension.Count);
    }

    [TestMethod]
    public async Task DispatchAsync_CtrlZOffWindows_Suspends()
    {
        FzfDispatchOutcome outcome = await PressCtrlZAsync(isWindows: false);

        Assert.AreEqual(FzfDispatchOutcome.Stopped, outcome);
        Assert.AreEqual(1, suspension.Count);
    }

    [TestMethod]
    public async Task DispatchAsync_CtrlZOnWindows_HasNoBinding()
    {
        FzfDispatchOutcome outcome = await PressCtrlZAsync(isWindows: true);

        Assert.AreEqual(FzfDispatchOutcome.Completed, outcome);
        Assert.AreEqual(0, suspension.Count);
        Assert.IsFalse(FzfKeymap.Build(KeymapFixture.Bindings(), KeymapFixture.Unix with { IsWindows = true }).IsBound(KeymapFixture.Key("ctrl-z")));
    }

    [TestMethod]
    public void Register_AddsOnlySigstop()
    {
        FzfActionRegistry registry = new();

        new FzfSuspendActionGroup().Register(registry);

        Assert.AreEqual("sigstop", registry.Names.Single());
        Assert.ThrowsExactly<ArgumentNullException>(() => new FzfSuspendActionGroup().Register(null!));
    }

    private async Task<FzfDispatchOutcome> PressCtrlZAsync(bool isWindows)
    {
        FzfKeymap keymap = FzfKeymap.Build(KeymapFixture.Bindings(), KeymapFixture.Unix with { IsWindows = isWindows });
        FzfActionDispatcher dispatcher = new(keymap, FzfActionRegistry.BuiltIn(), context);
        return await dispatcher.DispatchAsync(KeymapFixture.Key("ctrl-z"), CancellationToken.None);
    }
}
