using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq-1.8.2's <c>jv_dels</c>: a copy of a value without some of its keys, given in jq's sort order. An array loses
/// the elements at its number keys (negative ones counted from the end, fractions truncated) and in its slice keys;
/// an object loses its string keys; null is left as it is.
/// </summary>
internal static class JqKeyDeletion
{
    /// <summary>Deletes keys from a value.</summary>
    public static JqValue DeleteKeys(JqValue target, IReadOnlyList<JqValue> keys)
    {
        if (target.Kind == JqValueKind.Null || keys.Count == 0)
        {
            return target;
        }

        return target switch
        {
            JqArray array => DeleteElements(array, keys),
            JqObject members => DeleteMembers(members, keys),
            _ => throw new JqError($"Cannot delete fields from {JqValueText.KindName(target)}"),
        };
    }

    private static JqArray DeleteElements(JqArray array, IReadOnlyList<JqValue> keys)
    {
        int length = array.Elements.Count;
        HashSet<int> deleted = [];
        foreach (JqValue key in keys)
        {
            deleted.UnionWith(Positions(length, key));
        }

        return new JqArray(array.Elements.Where((_, index) => !deleted.Contains(index)));
    }

    private static IEnumerable<int> Positions(int length, JqValue key) => key switch
    {
        JqNumber number when double.IsNaN(number.Value) => [],
        JqNumber number => [Position(length, number.Value)],
        JqObject slice => SlicePositions(length, slice),
        _ => throw new JqError($"Cannot delete {JqValueText.KindName(key)} element of array"),
    };

    private static int Position(int length, double key)
    {
        int index = (int)Math.Clamp(key, -1.0 - length, int.MaxValue);
        return key < 0 ? length + index : index;
    }

    private static IEnumerable<int> SlicePositions(int length, JqObject slice)
    {
        (int start, int end) = JqSliceBounds.Parse(length, slice);
        return Enumerable.Range(start, end - start);
    }

    private static JqObject DeleteMembers(JqObject members, IReadOnlyList<JqValue> keys)
    {
        HashSet<string> deleted = new(StringComparer.Ordinal);
        foreach (JqValue key in keys)
        {
            deleted.Add(key is JqString name ? name.Value : throw new JqError($"Cannot delete {JqValueText.KindName(key)} field of object"));
        }

        return new JqObject(JqObjects.Members(members).Where(member => !deleted.Contains(member.Key)));
    }
}
