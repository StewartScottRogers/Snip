using System.Text;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq's total order on values (<c>jv_cmp</c>): null, false, true, numbers, strings by UTF-8 bytes, arrays element by
/// element, then objects by their sorted keys and then their values; and jq's truthiness. Past
/// <see cref="JqDepthLimit.Maximum"/> levels it raises <c>Comparison too deep</c>.
/// </summary>
internal static class JqValueOrder
{
    private const string TooDeep = "Comparison too deep";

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
        Stack<IEnumerator<Step>> open = new();
        int order = CompareOrOpen(new Step(left, right, 0), open);
        while (order == 0 && open.TryPeek(out IEnumerator<Step>? steps))
        {
            cancellation.ThrowIfCancellationRequested();
            if (steps.MoveNext())
            {
                order = CompareOrOpen(steps.Current, open);
            }
            else
            {
                open.Pop();
            }
        }

        return order;
    }

    // A non-zero result decides the order; zero leaves what is inside two arrays or objects open to be compared. A step
    // without values is the verdict on two arrays whose elements were all equal: the shorter one sorts first.
    private static int CompareOrOpen(Step step, Stack<IEnumerator<Step>> open)
    {
        if (step.Left is null)
        {
            return step.Verdict;
        }

        JqDepthLimit.Check(open.Count, TooDeep);
        int rank = Rank(step.Left).CompareTo(Rank(step.Right!));
        return rank != 0 ? rank : CompareSameKind(step.Left, step.Right!, open);
    }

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

    private static int CompareSameKind(JqValue left, JqValue right, Stack<IEnumerator<Step>> open) => left switch
    {
        JqNumber a => CompareNumbers(a, (JqNumber)right),
        JqString a => CompareStrings(a.Value, ((JqString)right).Value),
        JqArray a => OpenArrays(a.Elements, ((JqArray)right).Elements, open),
        JqObject a => CompareKeysAndOpen(a, (JqObject)right, open),
        _ => 0,
    };

    // jq-1.8.2 orders not-a-number as null when it meets a number, so NaN on the left sorts first and is never equal.
    private static int CompareNumbers(JqNumber left, JqNumber right)
    {
        if (double.IsNaN(left.Value))
        {
            return -1;
        }

        return double.IsNaN(right.Value) ? 1 : JqNumberComparison.Compare(left, right);
    }

    private static int CompareStrings(string left, string right)
    {
        return Encoding.UTF8.GetBytes(left).AsSpan().SequenceCompareTo(Encoding.UTF8.GetBytes(right));
    }

    private static int OpenArrays(IReadOnlyList<JqValue> left, IReadOnlyList<JqValue> right, Stack<IEnumerator<Step>> open)
    {
        IEnumerable<Step> elements = left.Zip(right, (a, b) => new Step(a, b, 0));
        open.Push(elements.Append(new Step(null, null, left.Count.CompareTo(right.Count))).GetEnumerator());
        return 0;
    }

    // jq compares two objects' sorted keys as two arrays, which is one level for the arrays and one more for their strings.
    private static int CompareKeysAndOpen(JqObject left, JqObject right, Stack<IEnumerator<Step>> open)
    {
        string[] leftKeys = SortedKeys(left);
        string[] rightKeys = SortedKeys(right);
        int keyArrayDepth = open.Count + 1;
        JqDepthLimit.Check(keyArrayDepth, TooDeep);
        int order = CompareKeys(leftKeys, rightKeys, keyArrayDepth + 1);
        if (order != 0)
        {
            return order;
        }

        open.Push(leftKeys.Select(key => new Step(Member(left, key), Member(right, key), 0)).GetEnumerator());
        return 0;
    }

    private static int CompareKeys(string[] left, string[] right, int depth)
    {
        for (int index = 0; index < left.Length && index < right.Length; index++)
        {
            JqDepthLimit.Check(depth, TooDeep);
            int order = CompareStrings(left[index], right[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    private static string[] SortedKeys(JqObject value) => [.. value.Keys.Order(Utf8Order.Instance)];

    private static JqValue Member(JqObject value, string key)
    {
        value.TryGetValue(key, out JqValue? member);
        return member!;
    }

    private readonly record struct Step(JqValue? Left, JqValue? Right, int Verdict);

    private sealed class Utf8Order : IComparer<string>
    {
        public static readonly Utf8Order Instance = new();

        public int Compare(string? x, string? y) => CompareStrings(x!, y!);
    }
}
