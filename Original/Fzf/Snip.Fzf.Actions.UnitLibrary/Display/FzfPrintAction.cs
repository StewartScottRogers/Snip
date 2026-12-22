using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Display;

/// <summary><c>print(...)</c>: queues its argument as a line to print before the accepted items (measured: <c>print(p1)+print()+print(p2)</c> prints <c>p1</c>, an empty line and <c>p2</c>).</summary>
internal sealed class FzfPrintAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "print";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(action);
        context.Get<IFzfPrintQueue>().Add(action.Argument!);
        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
