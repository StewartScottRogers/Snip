namespace Snip.RustRegex.Structure;

/// <summary>A text that is matched as it is.</summary>
/// <param name="Text">The text, never empty.</param>
public sealed record RustLiteral(string Text) : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth => false;

    /// <inheritdoc/>
    public override bool MayBeEmpty => false;

    /// <summary>Whether it is one Unicode character.</summary>
    internal bool IsOneCharacter => Text.Length == 1 || (Text.Length == 2 && char.IsSurrogatePair(Text, 0));
}
