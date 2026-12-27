using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq-1.8.2's <c>jv_set</c>: a copy of a value with one key set, null growing into an object or array as the key
/// asks, an array padded with nulls, and a slice of an array replaced by another array.
/// </summary>
internal static class JqValueSetting
{
    private const int LargestArrayIndex = int.MaxValue >> 2;

    /// <summary>
    /// Checks that a key of a value can be set and gives what sets it, so that the new member is made only once the
    /// key is known to be settable, as jq checks a key before it builds what goes there. A slice is checked only when
    /// its member is put in.
    /// </summary>
    /// <param name="target">The value to copy.</param>
    /// <param name="key">The key to set.</param>
    /// <returns>Makes the copy of the target with the given member at the key.</returns>
    public static Func<JqValue, JqValue> Prepare(JqValue target, JqValue key) => key switch
    {
        JqString name => PrepareMember(target, name),
        JqNumber index => PrepareElement(target, index),
        JqObject slice => member => SetSlice(target, slice, member),
        _ => throw Unsettable(target, key),
    };

    private static Func<JqValue, JqValue> PrepareMember(JqValue target, JqString name) => target switch
    {
        JqObject members => member => SetMember(members, name.Value, member),
        JqNull => member => SetMember(null, name.Value, member),
        _ => throw Unsettable(target, name),
    };

    private static Func<JqValue, JqValue> PrepareElement(JqValue target, JqNumber key)
    {
        if (target is not (JqArray or JqNull))
        {
            throw Unsettable(target, key);
        }

        int index = ElementIndex(target is JqArray array ? array.Elements.Count : 0, key.Value);
        return member => SetElement(Elements(target), index, member);
    }

    private static int ElementIndex(int count, double position)
    {
        if (double.IsNaN(position))
        {
            throw new JqError("Cannot set array element at NaN index");
        }

        int index = (int)Math.Clamp(position, int.MinValue, int.MaxValue);
        index = index < 0 ? index + count : index;
        if (index < 0)
        {
            throw new JqError("Out of bounds negative array index");
        }

        return index > LargestArrayIndex ? throw new JqError("Array index too large") : index;
    }

    private static JqError Unsettable(JqValue target, JqValue key) =>
        new($"Cannot update field at {JqValueText.KindName(key)} index of {JqValueText.KindName(target)}");

    private static List<JqValue> Elements(JqValue target) => target is JqArray array ? [.. array.Elements] : [];

    private static JqArray SetSlice(JqValue target, JqObject slice, JqValue member) => target switch
    {
        JqArray or JqNull => ReplaceSlice(Elements(target), slice, member),
        JqString => throw new JqError("Cannot update string slices"),
        _ => throw Unsettable(target, slice),
    };

    private static JqObject SetMember(JqObject? target, string name, JqValue member)
    {
        IEnumerable<KeyValuePair<string, JqValue>> members = target is null ? [] : JqObjects.Members(target);
        return new JqObject(members.Append(new(name, member)));
    }

    private static JqArray SetElement(List<JqValue> elements, int index, JqValue value)
    {
        elements.AddRange(Enumerable.Repeat(JqValue.Null, Math.Max(0, index + 1 - elements.Count)));
        elements[index] = value;
        return new JqArray(elements);
    }

    private static JqArray ReplaceSlice(List<JqValue> elements, JqObject slice, JqValue member)
    {
        (int start, int end) = JqSliceBounds.Parse(elements.Count, slice);
        if (member is not JqArray replacement)
        {
            throw new JqError("A slice of an array can only be assigned another array");
        }

        elements.RemoveRange(start, end - start);
        elements.InsertRange(start, replacement.Elements);
        return new JqArray(elements);
    }
}
