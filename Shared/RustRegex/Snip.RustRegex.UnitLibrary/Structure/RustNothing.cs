namespace Snip.RustRegex.Structure;

/// <summary>The empty pattern.</summary>
public sealed record RustNothing : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth => true;

    /// <inheritdoc/>
    public override bool MayBeEmpty => true;
}
