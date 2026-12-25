using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's total order on values (<c>jv_cmp</c>): null, false, true, numbers, strings by UTF-8 bytes, arrays element by
/// element, then objects by their sorted keys and then their values; and jq's truthiness.
/// </summary>
internal static class JqValueOrder
{
    /// <summary>
    /// Gets whether a value counts as true: everything but <c>null</c> and <c>false</c>.
    /// </summary>
    public static bool IsTruthy(JqValue value) => value.Kind != JqValueKind.Null && value != JqValue.False;

    /// <summary>
    /// Compares two values in jq's order.
    /// </summary>
    /// <returns>Negative, zero or positive as <paramref name="left"/> sorts before, with or after <paramref name="right"/>.</returns>
    public static int Compare(JqValue left, JqValue right, CancellationToken cancellation = default)
    {
        int rank = Rank(left).CompareTo(Rank(right));
        return rank != 0 ? rank : CompareSameKind(left, right, cancellation);
    }

    /// <summary>
    /// Gets whether two values are equal in jq's order.
    /// </summary>
    public static bool AreEqual(JqValue left, JqValue right, CancellationToken cancellation = default) => Compare(left, right, cancellation) == 0;

    private static int Rank(JqValue value) => value switch
    {
        JqBoolean boolean => boolean.Value ? 2 : 1,
        _ => value.Kind switch
        {
            JqValueKind.Null => 0,
            JqValueKind.Number => 3,
            JqValueKind.String => 4,
            JqValueKind.Array => 5,
            _ => 6,
        },
    };

    private static int CompareSameKind(JqValue left, JqValue right, CancellationToken cancellation) => left switch
    {
        JqNumber a => CompareNumbers(a.Value, ((JqNumber)right).Value),
        JqString a => CompareStrings(a.Value, ((JqString)right).Value),
        JqArray a => CompareLists(a.Elements, ((JqArray)right).Elements, cancellation),
        JqObject a => CompareObjects(a, (JqObject)right, cancellation),
        _ => 0,
    };

    // jq-1.8.2 orders not-a-number as null when it meets a number, so NaN on the left sorts first and is never equal.
    private static int CompareNumbers(double left, double right)
    {
        if (double.IsNaN(left))
        {
            return -1;
        }

        return double.IsNaN(right) ? 1 : left.CompareTo(right);
    }

    private static int CompareStrings(string left, string right)
    {
        return Encoding.UTF8.GetBytes(left).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right));
    }

    private static int CompareLists(IReadOnlyList<JqValue> left, IReadOnlyList<JqValue> right, CancellationToken cancellation)
    {
        for (int index = 0; index < left.Count && index < right.Count; index++)
        {
            cancellation.ThrowIfCancellationRequested();
            int order = Compare(left[index], right[index], cancellation);
            if (order != 0)
            {
                return order;
            }
        }

        return left.Count.CompareTo(right.Count);
    }

    private static int CompareObjects(JqObject left, JqObject right, CancellationToken cancellation)
    {
        JqValue[] leftKeys = SortedKeys(left);
        JqValue[] rightKeys = SortedKeys(right);
        int order = CompareLists(leftKeys, rightKeys, cancellation);
        if (order != 0)
        {
            return order;
        }

        return CompareLists(ValuesInKeyOrder(left, leftKeys), ValuesInKeyOrder(right, leftKeys), cancellation);
    }

    private static JqValue[] SortedKeys(JqObject value)
    {
        return [.. value.Keys.Order(Utf8Order.Instance).Select(key => (JqValue)new JqString(key))];
    }

    private static JqValue[] ValuesInKeyOrder(JqObject value, JqValue[] keys)
    {
        return [.. keys.Select(key => Member(value, ((JqString)key).Value))];
    }

    private static JqValue Member(JqObject value, string key)
    {
        value.TryGetValue(key, out JqValue? member);
        return member!;
    }

    private sealed class Utf8Order : IComparer<string>
    {
        public static readonly Utf8Order Instance = new();

        public int Compare(string? x, string? y) => CompareStrings(x!, y!);
    }
}
