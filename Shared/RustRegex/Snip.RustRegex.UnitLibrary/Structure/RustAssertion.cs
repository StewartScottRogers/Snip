namespace Snip.RustRegex.Structure;

/// <summary>A place in the text, such as the start of a line or a word boundary.</summary>
/// <param name="Text">How it is written.</param>
/// <param name="IsMultiline">Whether <c>^</c> and <c>$</c> match at the ends of each line there.</param>
public sealed record RustAssertion(string Text, bool IsMultiline) : RustNode
{
    /// <inheritdoc/>
    public override bool IsZeroWidth => true;

    /// <inheritdoc/>
    public override bool MayBeEmpty => true;
}
