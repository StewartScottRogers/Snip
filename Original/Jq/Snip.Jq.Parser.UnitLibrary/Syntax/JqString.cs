namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// A string literal: its text runs and its <c>\(...)</c> interpolations, in order.
/// </summary>
/// <param name="Format">The format the interpolations are written with: <c>text</c>, or the name after <c>@</c> (<c>@base64 "\(.)"</c>).</param>
/// <param name="Parts">The <see cref="JqStringText"/> runs and the interpolated queries.</param>
public sealed record JqString(string Format, IReadOnlyList<JqNode> Parts) : JqNode
{
    /// <summary>
    /// Gets a value indicating whether the string has no interpolation, so its value is known when it is parsed.
    /// </summary>
    public bool IsConstant => Parts.All(part => part is JqStringText);

    /// <summary>
    /// Gets the text of a string that has no interpolation.
    /// </summary>
    public string ConstantText => string.Concat(Parts.OfType<JqStringText>().Select(part => part.Value));

    /// <summary>
    /// Creates the string <paramref name="text"/>, with no format and no interpolation.
    /// </summary>
    /// <param name="text">The string's text.</param>
    /// <returns>The string literal.</returns>
    public static JqString Of(string text) => new("text", [new JqStringText(text)]);

    /// <inheritdoc/>
    internal override string? ConstantKind => IsConstant ? "string" : null;

    /// <inheritdoc/>
    public override string ToString() => Format == "text" && Parts.Count == 1 && IsConstant
        ? Parts[0].ToString()
        : $"(string @{Format}{string.Concat(Parts.Select(part => $" {part}"))})";
}
