using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Selection;

/// <summary><c>ignore</c>: does nothing; binding a key to it takes away the key's default.</summary>
public sealed class IgnoreAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "ignore";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken) =>
        ValueTask.FromResult(FzfActionResult.Continue);
}
