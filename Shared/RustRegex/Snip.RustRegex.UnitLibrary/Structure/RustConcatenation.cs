namespace Snip.RustRegex.Structure;

/// <summary>Two or more parts one after the other.</summary>
public sealed record RustConcatenation : RustNode
{
    internal RustConcatenation(IReadOnlyList<RustNode> parts)
    {
        Parts = parts;
        IsZeroWidth = parts.All(part => part.IsZeroWidth);
        MayBeEmpty = parts.All(part => part.MayBeEmpty);
    }

    /// <inheritdoc/>
    public override bool IsZeroWidth { get; }

    /// <inheritdoc/>
    public override bool MayBeEmpty { get; }

    /// <inheritdoc/>
    public override IReadOnlyList<RustNode> Parts { get; }
}
