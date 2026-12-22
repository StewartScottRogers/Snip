using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>What the output of a <c>transform</c>, <c>transform-*</c> or <c>bg-transform-*</c> command is put to.</summary>
internal interface IFzfTransformTarget
{
    /// <summary>Gets a value indicating whether the target takes the whole output rather than its first line.</summary>
    bool TakesEveryLine { get; }

    /// <summary>Whether the target can be changed in this finder; when it cannot, the command does not run.</summary>
    /// <param name="context">The finder's services.</param>
    /// <returns>True when it can.</returns>
    bool CanChange(FzfActionContext context);

    /// <summary>Puts <paramref name="output"/> to use.</summary>
    /// <param name="context">The finder's services.</param>
    /// <param name="output">The command's output.</param>
    /// <param name="cancellationToken">Cancels an action the output runs.</param>
    /// <returns>Whether the rest of the action list runs.</returns>
    ValueTask<FzfActionResult> ApplyAsync(FzfActionContext context, FzfTransformOutput output, CancellationToken cancellationToken);
}
