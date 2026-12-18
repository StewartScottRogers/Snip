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
    /// Sets a key of a value. The new member is made only once the key is known to be settable, as jq checks a key
    /// before it builds what goes there.
    /// </summary>
    public static JqValue Set(JqValue target, JqValue key, Func<JqValue> member) => key switch
    {
        JqString name => SetMember(target, name, member),
        JqNumber index => SetElement(target, index, member),
        JqObject slice => SetSlice(target, slice, member),
        _ => throw Unsettable(target, key),
    };

    private static JqObject SetMember(JqValue target, JqString name, Func<JqValue> member) => target switch
    {
        JqObject members => SetMember(members, name.Value, member()),
        JqNull => SetMember(null, name.Value, member()),
        _ => throw Unsettable(target, name),
    };

    private static JqArray SetElement(JqValue target, JqNumber index, Func<JqValue> member)
    {
        return target is JqArray or JqNull ? SetElement(Elements(target), index.Value, member) : throw Unsettable(target, index);
    }

    private static JqError Unsettable(JqValue target, JqValue key) =>
        new($"Cannot update field at {JqValueText.KindName(key)} index of {JqValueText.KindName(target)}");

    private static List<JqValue> Elements(JqValue target) => target is JqArray array ? [.. array.Elements] : [];

    private static JqArray SetSlice(JqValue target, JqObject slice, Func<JqValue> member) => target switch
    {
        JqArray or JqNull => SetSlice(Elements(target), slice, member()),
        JqString => throw new JqError("Cannot update string slices"),
        _ => throw Unsettable(target, slice),
    };

    private static JqObject SetMember(JqObject? target, string name, JqValue member)
    {
        IEnumerable<KeyValuePair<string, JqValue>> members = target is null ? [] : JqObjects.Members(target);
        return new JqObject(members.Append(new(name, member)));
    }

    private static JqArray SetElement(List<JqValue> elements, double position, Func<JqValue> member)
    {
        if (double.IsNaN(position))
        {
            throw new JqError("Cannot set array element at NaN index");
        }

        int index = (int)Math.Clamp(position, int.MinValue, int.MaxValue);
        index = index < 0 ? index + elements.Count : index;
        if (index < 0)
        {
            throw new JqError("Out of bounds negative array index");
        }

        if (index > LargestArrayIndex)
        {
            throw new JqError("Array index too large");
        }

        JqValue value = member();
        elements.AddRange(Enumerable.Repeat(JqValue.Null, Math.Max(0, index + 1 - elements.Count)));
        elements[index] = value;
        return new JqArray(elements);
    }

    private static JqArray SetSlice(List<JqValue> elements, JqObject slice, JqValue member)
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
