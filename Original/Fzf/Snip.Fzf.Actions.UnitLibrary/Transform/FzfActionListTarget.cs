using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// The target of <c>transform</c> and <c>bg-transform</c>: runs the output, line ends around it removed, as an action
/// list. A list fzf does not accept runs nothing. A list that ends the finder also ends the list the transform is in
/// (measured: <c>transform(echo accept)+put(zz)</c> under <c>--print-query</c> prints an empty query).
/// </summary>
internal sealed class FzfActionListTarget : IFzfTransformTarget
{
    /// <inheritdoc/>
    public bool TakesEveryLine => true;

    /// <inheritdoc/>
    public bool CanChange(FzfActionContext context) => true;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ApplyAsync(FzfActionContext context, FzfTransformOutput output, CancellationToken cancellationToken)
    {
        if (!FzfActionList.TryParse(output.Text.Trim('\r', '\n'), output.PressedCharacter, out IReadOnlyList<FzfBoundAction>? actions))
        {
            return ValueTask.FromResult(FzfActionResult.Continue);
        }

        // A bare put types the key that ran the transform, even when a background one ends after another key.
        string pressed = output.PressedCharacter.ToString();
        return context.Get<FzfActionDispatcher>().RunAsync(
            [.. actions.Select(action => action is { Name: "put", Argument: null } ? new FzfBoundAction("put", pressed, FzfActionArgumentForm.Delimited) : action)],
            cancellationToken);
    }
}
