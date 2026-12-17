namespace Snip.Jq.Json.Values;

/// <summary>jq's <c>true</c> or <c>false</c>; the instances are <see cref="JqValue.True"/> and <see cref="JqValue.False"/>.</summary>
public sealed class JqBoolean : JqValue
{
    internal JqBoolean(bool value)
    {
        Value = value;
    }

    /// <summary>Gets the boolean this value holds.</summary>
    public bool Value { get; }

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Boolean;
}
