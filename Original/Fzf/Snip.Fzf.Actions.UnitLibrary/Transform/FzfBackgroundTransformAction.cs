using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;

namespace Snip.Fzf.Actions.Transform;

/// <summary>
/// fzf's <c>bg-transform(...)</c> and <c>bg-transform-NAME(...)</c>: queues a command in
/// <see cref="FzfBackgroundTransforms"/>, which puts its output to the target once it ends.
/// </summary>
/// <param name="name">The action's name.</param>
/// <param name="target">What the output is for.</param>
internal sealed class FzfBackgroundTransformAction(string name, IFzfTransformTarget target) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        if (target.CanChange(context))
        {
            Rune pressed = context.Get<IFzfQueryService>().PressedCharacter;
            context.Get<FzfBackgroundTransforms>().Queue(
                action,
                FzfTransformCommand.Prepare(context, action.Argument ?? string.Empty, target, inBackground: true),
                (text, applyCancellation) => target.ApplyAsync(context, new FzfTransformOutput(text, pressed), applyCancellation));
        }

        return ValueTask.FromResult(FzfActionResult.Continue);
    }
}
