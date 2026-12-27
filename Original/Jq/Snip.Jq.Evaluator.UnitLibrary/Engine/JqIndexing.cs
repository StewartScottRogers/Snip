using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's <c>.[k]</c>, <c>.[a:b]</c>, <c>.[]</c> and <c>..</c> on values, with jq-1.8.2's results and error messages.
/// </summary>
internal static class JqIndexing
{
    private static readonly Dictionary<(JqValueKind Target, JqValueKind Key), Func<JqValue, JqValue, CancellationToken, JqValue>> Indexers = new()
    {
        [(JqValueKind.Object, JqValueKind.String)] = (target, key, _) => ((JqObject)target).TryGetValue(((JqString)key).Value, out JqValue? member) ? member : JqValue.Null,
        [(JqValueKind.Array, JqValueKind.Number)] = (target, key, _) => Element((JqArray)target, ((JqNumber)key).Value),
        [(JqValueKind.Array, JqValueKind.Array)] = (target, key, cancellation) => Positions((JqArray)target, (JqArray)key, cancellation),
        [(JqValueKind.Array, JqValueKind.Object)] = SliceByObject,
        [(JqValueKind.String, JqValueKind.Object)] = SliceByObject,
        [(JqValueKind.Null, JqValueKind.String)] = (_, _, _) => JqValue.Null,
        [(JqValueKind.Null, JqValueKind.Number)] = (_, _, _) => JqValue.Null,
        [(JqValueKind.Null, JqValueKind.Object)] = (_, _, _) => JqValue.Null,
    };

    /// <summary>
    /// Indexes a value by a key: an object by a string, an array by a number, by a sub-array (its positions) or by a
    /// <c>{"start", "end"}</c> object (a slice), a string by such an object, and null by a string, number or object.
    /// </summary>
    public static JqValue Index(JqValue target, JqValue key, CancellationToken cancellation = default)
    {
        return Indexers.TryGetValue((target.Kind, key.Kind), out Func<JqValue, JqValue, CancellationToken, JqValue>? indexer)
            ? indexer(target, key, cancellation)
            : throw new JqError($"Cannot index {JqValueText.KindName(target)} with {JqValueText.Describe(key)}");
    }


    /// <summary>Slices an array or a string by code points; null slices to null.</summary>
    public static JqValue Slice(JqValue target, JqValue from, JqValue to) => target switch
    {
        JqArray or JqString => SliceSequence(target, from, to),
        _ => target.Kind == JqValueKind.Null ? JqValue.Null : throw SliceKeyError(target, from, to),
    };


    /// <summary>Gets an array's elements or an object's values.</summary>
    public static IEnumerable<JqValue> Iterate(JqValue value) => value switch
    {
        JqArray array => array.Elements,
        JqObject members => members.Keys.Select(key => Index(members, new JqString(key))),
        _ => throw new JqError($"Cannot iterate over {JqValueText.Describe(value)}"),
    };

    /// <summary>Gets a value and every value inside it, depth first, parents before children.</summary>
    public static IEnumerable<JqValue> RecurseAll(JqValue value)
    {
        return JqDepthFirst.Enumerate(value, item => item is JqArray or JqObject ? Iterate(item) : []);
    }

    private static JqValue Element(JqArray array, double position)
    {
        int index = (int)Math.Floor(position);
        index = index < 0 ? index + array.Elements.Count : index;
        return index >= 0 && index < array.Elements.Count ? array.Elements[index] : JqValue.Null;
    }

    private static JqArray Positions(JqArray haystack, JqArray needle, CancellationToken cancellation)
    {
        IReadOnlyList<JqValue> items = haystack.Elements;
        IReadOnlyList<JqValue> pattern = needle.Elements;
        IEnumerable<int> starts = pattern.Count == 0
            ? []
            : Enumerable.Range(0, Math.Max(0, items.Count - pattern.Count + 1))
                .Where(start => IsAt(items, start, pattern, cancellation));
        return new JqArray(starts.Select(start => (JqValue)new JqNumber(start)));
    }

    private static bool IsAt(IReadOnlyList<JqValue> items, int start, IReadOnlyList<JqValue> pattern, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        return pattern.Select((item, offset) => JqValueEquality.AreEqual(items[start + offset], item, cancellation)).All(match => match);
    }

    private static JqValue SliceSequence(JqValue target, JqValue from, JqValue to)
    {
        if (!IsBound(from) || !IsBound(to))
        {
            throw SliceIndicesError();
        }

        return target is JqArray array ? SliceArray(array, from, to) : SliceString(((JqString)target).Value, from, to);
    }

    private static JqValue SliceByObject(JqValue target, JqValue key, CancellationToken cancellation)
    {
        JqObject bounds = (JqObject)key;
        return bounds.TryGetValue("start", out JqValue? from) && bounds.TryGetValue("end", out JqValue? to)
            ? Slice(target, from, to)
            : throw SliceIndicesError();
    }

    private static JqError SliceIndicesError() => new("Array/string slice indices must be integers");

    private static bool IsBound(JqValue value) => value is JqNumber || value.Kind == JqValueKind.Null;

    private static JqError SliceKeyError(JqValue target, JqValue from, JqValue to)
    {
        JqObject key = new([new("start", from), new("end", to)]);
        return new JqError($"Cannot index {JqValueText.KindName(target)} with {JqValueText.Describe(key)}");
    }

    private static (int Start, int End) Bounds(int length, JqValue from, JqValue to)
    {
        int start = Clamp(from is JqNumber a ? Math.Floor(a.Value) : 0, length);
        int end = Clamp(to is JqNumber b ? Math.Ceiling(b.Value) : length, length);
        return (start, Math.Max(start, end));
    }

    private static int Clamp(double position, int length)
    {
        double absolute = position < 0 ? position + length : position;
        return (int)Math.Clamp(absolute, 0, length);
    }

    private static JqArray SliceArray(JqArray array, JqValue from, JqValue to)
    {
        (int start, int end) = Bounds(array.Elements.Count, from, to);
        return new JqArray(array.Elements.Skip(start).Take(end - start));
    }

    private static JqString SliceString(string text, JqValue from, JqValue to)
    {
        Rune[] runes = [.. text.EnumerateRunes()];
        (int start, int end) = Bounds(runes.Length, from, to);
        return new JqString(string.Concat(runes.Skip(start).Take(end - start)));
    }
}
