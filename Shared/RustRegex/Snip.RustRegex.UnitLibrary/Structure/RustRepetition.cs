namespace Snip.RustRegex.Structure;

/// <summary>A part a number of times.</summary>
/// <param name="Repeated">The part.</param>
/// <param name="Minimum">The fewest times.</param>
/// <param name="Maximum">The most times; null when there is no end.</param>
public sealed record RustRepetition(RustNode Repeated, uint Minimum, uint? Maximum) : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth { get; } = Repeated.IsZeroWidth;

    /// <inheritdoc/>
    public override bool MayBeEmpty { get; } = Minimum == 0 || Repeated.MayBeEmpty;

    /// <inheritdoc/>
    public override IReadOnlyList<RustNode> Parts { get; } = [Repeated];
}
