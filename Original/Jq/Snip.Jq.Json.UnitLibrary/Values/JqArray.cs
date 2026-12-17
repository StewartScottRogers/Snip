namespace Snip.Jq.Json.Values;

/// <summary>A jq array.</summary>
public sealed class JqArray : JqValue
{
    private readonly JqValue[] elements;

    /// <summary>Initializes a new instance of the <see cref="JqArray"/> class holding <paramref name="elements"/> in order.</summary>
    /// <param name="elements">The elements of the array.</param>
    public JqArray(IEnumerable<JqValue> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        this.elements = [.. elements];
    }

    /// <summary>Gets the elements of the array, in order.</summary>
    public IReadOnlyList<JqValue> Elements => elements;

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Array;
}
