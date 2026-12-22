using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>
/// <c>left-click</c>'s default (fzf's <c>actClick</c>, which <c>--bind</c> cannot name). It does nothing:
/// <see cref="FzfMouseHandler"/> has moved the cursor to the clicked item before any click binding runs.
/// </summary>
public sealed class FzfClickAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => FzfInternalActionNames.Click;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken) =>
        ValueTask.FromResult(FzfActionResult.Continue);
}
