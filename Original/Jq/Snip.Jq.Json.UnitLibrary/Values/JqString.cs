namespace Snip.Jq.Json.Values;

/// <summary>A jq string.</summary>
/// <param name="value">The text of the string.</param>
public sealed class JqString(string value) : JqValue
{
    /// <summary>Gets the text of the string.</summary>
    public string Value { get; } = value ?? throw new ArgumentNullException(nameof(value));

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.String;
}
