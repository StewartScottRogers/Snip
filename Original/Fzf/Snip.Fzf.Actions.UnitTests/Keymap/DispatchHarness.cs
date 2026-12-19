using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// A dispatcher over a keymap from fzf options, whose actions only record what they did: <c>execute-silent</c> logs
/// its argument, <c>put</c> and <c>change-query</c> edit the query, <c>toggle</c> changes the marks,
/// <c>backward-delete-char/eof</c> asks for <c>backward-eof</c>, <c>trigger</c> triggers keys, and <c>accept</c> and
/// <c>abort</c> stop the list.
/// </summary>
internal sealed class DispatchHarness
{
    public DispatchHarness(params string[] arguments)
    {
        FzfActionRegistry registry = new();
        Add(registry, "up", (_, _) => FzfActionResult.Continue);
        Add(registry, "execute-silent", (_, _) => FzfActionResult.Continue);
        Add(registry, "put", (_, action) => Edit(State.Query + action.Argument));
        Add(registry, "change-query", (_, action) => Edit(action.Argument!));
        Add(registry, "toggle", (_, _) => Mark());
        Add(registry, "backward-delete-char/eof", (context, _) =>
        {
            context.Get<FzfActionDispatcher>().RequestBackwardEof();
            return FzfActionResult.Continue;
        });
        Add(registry, "accept", (_, _) => FzfActionResult.Stop);
        Add(registry, "abort", (_, _) => FzfActionResult.Stop);
        registry.Add(new ScriptedAction("trigger", async (context, action) =>
        {
            Log.Add($"trigger({action.Argument})");
            await context.Get<FzfActionDispatcher>().TriggerAsync(action.Argument!.Split(',').Select(FzfBindingTrigger.Key), CancellationToken.None);
            return FzfActionResult.Continue;
        }));
        Context.Provide<IFzfDispatchState>(State);
        Dispatcher = new FzfActionDispatcher(KeymapFixture.Build(arguments), registry, Context);
    }

    public FakeDispatchState State { get; } = new();

    public FzfActionContext Context { get; } = new();

    public FzfActionDispatcher Dispatcher { get; }

    public List<string> Log { get; } = [];

    public string LogText => string.Join("|", Log);

    public ValueTask<FzfDispatchOutcome> Press(string key) => Dispatcher.DispatchAsync(FzfBindingTrigger.Key(key), CancellationToken.None);

    private void Add(FzfActionRegistry registry, string name, Func<FzfActionContext, FzfBoundAction, FzfActionResult> script) =>
        registry.Add(new ScriptedAction(name, (context, action) =>
        {
            Log.Add(action.Argument is null ? name : $"{name}({action.Argument})");
            return script(context, action);
        }));

    private FzfActionResult Edit(string query)
    {
        State.Query = query;
        return FzfActionResult.Continue;
    }

    private FzfActionResult Mark()
    {
        State.MarksVersion++;
        return FzfActionResult.Continue;
    }
}
