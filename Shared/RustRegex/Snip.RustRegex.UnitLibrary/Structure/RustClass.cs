namespace Snip.RustRegex.Structure;

/// <summary>One character of a set.</summary>
/// <param name="Set">The set.</param>
/// <param name="IsBytes">Whether what matches is a byte, as without Unicode, and not a character.</param>
public sealed record RustClass(CharacterSet Set, bool IsBytes) : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth => false;

    /// <inheritdoc/>
    public override bool MayBeEmpty => false;
}
