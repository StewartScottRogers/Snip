using Snip.Fzf.Actions.Registry;

namespace Snip.Fzf.Actions.Transform;

/// <summary>A background transform whose command has ended, for <see cref="FzfBackgroundTransforms.ApplyAsync"/>.</summary>
public sealed class FzfFinishedTransform
{
    /// <summary>Initializes a new instance of the <see cref="FzfFinishedTransform"/> class.</summary>
    /// <param name="generation">How many <c>bg-cancel</c>s had run when the transform was queued.</param>
    /// <param name="apply">Puts the output to its target.</param>
    internal FzfFinishedTransform(long generation, Func<CancellationToken, ValueTask<FzfActionResult>> apply)
    {
        Generation = generation;
        Apply = apply;
    }

    /// <summary>Gets how many <c>bg-cancel</c>s had run when the transform was queued.</summary>
    internal long Generation { get; }

    /// <summary>Gets what puts the output to its target.</summary>
    internal Func<CancellationToken, ValueTask<FzfActionResult>> Apply { get; }
}
