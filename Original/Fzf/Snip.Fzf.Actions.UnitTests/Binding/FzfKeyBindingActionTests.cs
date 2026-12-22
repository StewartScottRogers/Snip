using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Binding;

/// <summary>
/// <c>unbind</c>, <c>rebind</c> and <c>toggle-bind</c> changing what later key presses run. Measured with fzf 0.76.0
/// under <c>script</c> in WSL on 2026-12-21: a bound <c>execute-silent(echo hit >> log)</c> and <c>--print-query</c>.
/// </summary>
[TestClass]
public sealed class FzfKeyBindingActionTests
{
    [TestMethod]
    public async Task BindActions_ChangeWhatAKeyRuns()
    {
        Finder finder = new("x:execute-silent(hit),1:unbind(x),2:rebind(x),3:toggle-bind(x)");

        await finder.PressAsync("x", "1", "x", "2", "x", "3", "x", "3", "x");

        Assert.AreEqual(3, finder.Hits);
        Assert.AreEqual("xx", finder.Query);
    }

    [TestMethod]
    public async Task ToggleBind_CountsAKeyNamedTwiceOnce()
    {
        Finder finder = new("x:execute-silent(hit),3:toggle-bind(x,x)");

        await finder.PressAsync("3", "x", "3", "x");

        Assert.AreEqual(1, finder.Hits);
        Assert.AreEqual("x", finder.Query);
    }

    [TestMethod]
    public async Task ToggleBind_CountsTwoSpellingsOfOneKeyOnce()
    {
        Finder finder = new("enter:execute-silent(hit),3:toggle-bind(enter,return)");

        await finder.PressAsync("3", "enter");

        Assert.AreEqual(0, finder.Hits);
    }

    [TestMethod]
    public async Task Rebind_RestoresADefaultBinding()
    {
        Finder finder = new("x:unbind(up),y:rebind(up)");

        await finder.PressAsync("x", "up");
        int whileUnbound = finder.Ups;
        await finder.PressAsync("y", "up");

        Assert.AreEqual(0, whileUnbound);
        Assert.AreEqual(1, finder.Ups);
    }

    [TestMethod]
    public async Task UnbindAndRebind_ReachAnEventInTheSameRound()
    {
        Finder finder = new("change:execute-silent(hit),1:unbind(change)+put(q),2:rebind(change)+put(r)");

        await finder.PressAsync("1");
        int whileUnbound = finder.Hits;
        await finder.PressAsync("2");

        Assert.AreEqual(0, whileUnbound);
        Assert.AreEqual(1, finder.Hits);
    }

    private sealed class Finder
    {
        private readonly FzfActionDispatcher dispatcher;
        private readonly FakeQueryService query = new(string.Empty);

        public Finder(string bindings)
        {
            FzfActionRegistry registry = new();
            new FzfBindingActionGroup().Register(registry);
            new FzfEditingActionGroup().Register(registry);
            registry.Add(new ScriptedAction("execute-silent", (_, _) => Count(() => Hits++)));
            registry.Add(new ScriptedAction("up", (_, _) => Count(() => Ups++)));
            FzfActionContext context = new();
            context.Provide<IFzfQueryService>(query);
            context.Provide<IFzfDispatchState>(new EditorDispatchState(query.Editor));
            dispatcher = new FzfActionDispatcher(KeymapFixture.Build("--bind", bindings), registry, context);
        }

        public int Hits { get; private set; }

        public int Ups { get; private set; }

        public string Query => query.Editor.Text;

        public async Task PressAsync(params string[] keys)
        {
            foreach (string key in keys)
            {
                Assert.AreEqual(FzfDispatchOutcome.Completed, await dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None));
            }
        }

        private static FzfActionResult Count(Action count)
        {
            count();
            return FzfActionResult.Continue;
        }
    }
}
