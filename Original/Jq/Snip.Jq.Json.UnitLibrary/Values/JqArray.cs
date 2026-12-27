using System.Collections.Immutable;

namespace Snip.Jq.Json.Values;

/// <summary>A jq array. It never changes; <see cref="With"/> and <see cref="Concat"/> give a changed one.</summary>
public sealed class JqArray : JqValue
{
    // At this length a changed copy shares its elements instead of copying them all.
    private const int SharedLength = 32;

    // An addition shares only when it is at most this fraction of the array it is added to: a longer one costs as much
    // as a flat copy of both.
    private const int SharedAdditionDivisor = 8;

    private readonly IReadOnlyList<JqValue> elements;

    /// <summary>Initializes a new instance of the <see cref="JqArray"/> class holding <paramref name="elements"/> in order.</summary>
    /// <param name="elements">The elements of the array.</param>
    public JqArray(IEnumerable<JqValue> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        this.elements = (JqValue[])[.. elements];
    }

    private JqArray(ImmutableList<JqValue> elements)
    {
        this.elements = elements;
    }

    /// <summary>Gets the elements of the array, in order.</summary>
    public IReadOnlyList<JqValue> Elements => elements;

    /// <inheritdoc/>
    public override JqValueKind Kind => JqValueKind.Array;

    /// <summary>
    /// Gets an array with one element replaced, or added past the end after as many nulls as it takes; this array stays
    /// as it is. In a long array the two share what did not change, so that changing every element takes
    /// <c>n log n</c> time rather than the square of the length.
    /// </summary>
    /// <param name="index">The position of the element, zero or more.</param>
    /// <param name="value">The element to put there.</param>
    /// <returns>The changed array.</returns>
    public JqArray With(int index, JqValue value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentNullException.ThrowIfNull(value);
        if (elements.Count < SharedLength || index > elements.Count)
        {
            return new JqArray(Padded(index, value));
        }

        ImmutableList<JqValue> shared = elements as ImmutableList<JqValue> ?? [.. elements];
        return new JqArray(index == shared.Count ? shared.Add(value) : shared.SetItem(index, value));
    }

    /// <summary>
    /// Gets an array with the elements of this one and then those of <paramref name="other"/>; both stay as they are.
    /// When a short array is added to a long one the result shares the long one's elements, so that building an array
    /// by adding to it again and again takes <c>n log n</c> time rather than the square of the length.
    /// </summary>
    /// <param name="other">The array to put after this one.</param>
    /// <returns>The joined array.</returns>
    public JqArray Concat(JqArray other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (elements.Count < SharedLength || other.elements.Count > elements.Count / SharedAdditionDivisor)
        {
            return new JqArray(elements.Concat(other.elements));
        }

        ImmutableList<JqValue> shared = elements as ImmutableList<JqValue> ?? [.. elements];
        return new JqArray(other.elements.Aggregate(shared, (joined, element) => joined.Add(element)));
    }

    private JqValue[] Padded(int index, JqValue value)
    {
        JqValue[] changed = new JqValue[Math.Max(elements.Count, index + 1)];
        Array.Fill(changed, Null);
        for (int position = 0; position < elements.Count; position++)
        {
            changed[position] = elements[position];
        }

        changed[index] = value;
        return changed;
    }
}
