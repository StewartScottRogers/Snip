namespace Snip.Jq.Json.Values;

/// <summary>jq's <c>null</c>; its one instance is <see cref="JqValue.Null"/>.</summary>
public sealed class JqNull : JqValue
{
    internal JqNull()
    {
    }

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Null;
}
