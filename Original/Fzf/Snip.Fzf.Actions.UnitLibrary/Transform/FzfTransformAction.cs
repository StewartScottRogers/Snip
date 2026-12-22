using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Registry;
using Snip.Fzf.Options.Typed.Binding;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Actions.Transform;

/// <summary>fzf's <c>transform(...)</c> and <c>transform-NAME(...)</c>: waits for a command and puts its output to the target.</summary>
/// <param name="name">The action's name.</param>
/// <param name="target">What the output is for.</param>
internal sealed class FzfTransformAction(string name, IFzfTransformTarget target) : IFzfAction
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public async ValueTask<FzfActionResult> ExecuteAsync(FzfActionContext context, FzfBoundAction action, CancellationToken cancellationToken)
    {
        if (!target.CanChange(context))
        {
            return FzfActionResult.Continue;
        }

        string text;
        using (FzfTransformCommand command = FzfTransformCommand.Prepare(context, action.Argument ?? string.Empty, target, inBackground: false))
        {
            text = await command.RunAsync(context.Get<IFzfProcessRunner>(), cancellationToken);
        }

        return await target.ApplyAsync(context, new FzfTransformOutput(text, context.Get<IFzfQueryService>().PressedCharacter), cancellationToken);
    }
}
