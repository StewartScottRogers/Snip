namespace Snip.RustRegex.Structure;

/// <summary>A capture group.</summary>
/// <param name="Captured">What it captures.</param>
public sealed record RustCapture(RustNode Captured) : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth { get; } = Captured.IsZeroWidth;

    /// <inheritdoc/>
    public override bool MayBeEmpty { get; } = Captured.MayBeEmpty;

    /// <inheritdoc/>
    public override IReadOnlyList<RustNode> Parts { get; } = [Captured];
}
