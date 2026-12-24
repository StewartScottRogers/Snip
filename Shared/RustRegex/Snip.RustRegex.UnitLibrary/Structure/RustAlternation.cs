namespace Snip.RustRegex.Structure;

/// <summary>One of two or more parts.</summary>
public sealed record RustAlternation : RustNode
{
    internal RustAlternation(IReadOnlyList<RustNode> parts)
    {
        Parts = parts;
        IsZeroWidth = parts.All(part => part.IsZeroWidth);
        MayBeEmpty = parts.Any(part => part.MayBeEmpty);
    }

    /// <inheritdoc/>
    public override bool IsZeroWidth { get; }

    /// <inheritdoc/>
    public override bool MayBeEmpty { get; }

    /// <inheritdoc/>
    public override IReadOnlyList<RustNode> Parts { get; }
}
