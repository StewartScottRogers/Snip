using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Keymap;

/// <summary>
/// A dispatcher over a keymap from fzf options, whose actions only record what they did: <c>execute-silent</c> logs
/// its argument, <c>put</c> and <c>change-query</c> edit the query, <c>toggle</c> changes the marks,
/// <c>backward-delete-char/eof</c> asks for <c>backward-eof</c>, <c>trigger</c> triggers keys, <c>accept</c>,
/// <c>abort</c> and <c>cancel</c> stop the list, and <c>hide-input</c> and <c>show-input</c> hide and show the input section.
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
        foreach (string name in (string[])["track-current", "toggle-track", "toggle-track-current", "untrack-current"])
        {
            Add(registry, name, (_, _) => FzfActionResult.Continue);
        }

        Add(registry, "hide-input", (_, _) => HideInput(true));
        Add(registry, "show-input", (_, _) => HideInput(false));
        Add(registry, "accept", (_, _) => FzfActionResult.Stop);
        Add(registry, "abort", (_, _) => FzfActionResult.Stop);
        Add(registry, "cancel", (_, _) => FzfActionResult.Stop);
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

    /// <summary>Runs one action as the output of a <c>bg-transform</c> command.</summary>
    public ValueTask<FzfDispatchOutcome> FinishInBackground(string name, string? argument) => Dispatcher.DispatchBackgroundResultAsync(
        token => Dispatcher.RunAsync([new FzfBoundAction(name, argument, argument is null ? FzfActionArgumentForm.None : FzfActionArgumentForm.Delimited)], token),
        CancellationToken.None);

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

    private FzfActionResult HideInput(bool isHidden)
    {
        State.IsInputHidden = isHidden;
        return FzfActionResult.Continue;
    }

    private FzfActionResult Mark()
    {
        State.MarksVersion++;
        return FzfActionResult.Continue;
    }
}
