using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Movement;

/// <summary><c>best</c>: in raw mode the cursor to the best-ranked match, otherwise to the first entry as <c>first</c>.</summary>
public sealed class FzfBestAction : IFzfAction
{
    /// <inheritdoc/>
    public string Name => "best";

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        FzfListMovement movement = FzfListMovement.From(context);
        IFzfRawList raw = context.Get<IFzfRawList>();
        if (!raw.IsRaw)
        {
            movement.SetAndConstrain(0);
        }
        else if (raw.BestMatch is { } best)
        {
            movement.SetAndConstrain(movement.Selection.Results.FindIndex(best.Index));
        }
        else
        {
            movement.Constrain();
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
