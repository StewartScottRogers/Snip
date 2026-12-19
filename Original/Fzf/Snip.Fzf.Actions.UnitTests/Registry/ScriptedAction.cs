using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Registry;

/// <summary>A test action that runs a script and says whether the list goes on.</summary>
internal sealed class ScriptedAction(string name, Func<FzfActionContext, FzfBoundAction, ValueTask<FzfActionResult>> script) : IFzfAction
{
    public ScriptedAction(string name, Func<FzfActionContext, FzfBoundAction, FzfActionResult> script)
        : this(name, (context, action) => ValueTask.FromResult(script(context, action)))
    {
    }

    public string Name { get; } = name;

    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken) =>
        script(context, action);
}
