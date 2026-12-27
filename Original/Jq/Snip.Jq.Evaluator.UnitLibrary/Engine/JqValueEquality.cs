using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// jq-1.8.2's <c>jv_equal</c>, which <c>==</c>, <c>!=</c>, array subtraction and <c>index</c> use. One array or object
/// equals itself without being looked into, however deep it is. Objects are compared member by member in the left one's
/// key order, their sizes last, and past <see cref="JqDepthLimit.Maximum"/> levels it raises <c>Equality check too deep</c>.
/// </summary>
internal static class JqValueEquality
{
    private const string TooDeep = "Equality check too deep";

    /// <summary>Gets whether two values are equal.</summary>
    /// <param name="left">The left value.</param>
    /// <param name="right">The right value.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    public static bool AreEqual(JqValue left, JqValue right, CancellationToken cancellation = default)
    {
        // One look before the work: an array equal to itself is answered without going into it.
        cancellation.ThrowIfCancellationRequested();
        Stack<IEnumerator<(JqValue? Left, JqValue? Right)>> open = new();
        bool equal = Matches(left, right, open);
        while (equal && open.TryPeek(out IEnumerator<(JqValue? Left, JqValue? Right)>? pairs))
        {
            cancellation.ThrowIfCancellationRequested();
            if (pairs.MoveNext())
            {
                equal = Matches(pairs.Current.Left, pairs.Current.Right, open);
            }
            else
            {
                open.Pop();
            }
        }

        return equal;
    }

    // False decides the answer; true leaves the pairs inside an array or object open to be matched. A pair of nothing
    // stands for a member the right object lacks, or one it has too many.
    private static bool Matches(JqValue? left, JqValue? right, Stack<IEnumerator<(JqValue? Left, JqValue? Right)>> open)
    {
        if (left is null)
        {
            return false;
        }

        JqDepthLimit.Check(open.Count, TooDeep);
        if (left.Kind != right!.Kind)
        {
            return false;
        }

        return left switch
        {
            JqArray array => ReferenceEquals(left, right) || MatchArrays(array, (JqArray)right, open),
            JqObject members => ReferenceEquals(left, right) || Open(Members(members, (JqObject)right), open),
            _ => AreEqualScalars(left, right),
        };
    }

    private static bool MatchArrays(JqArray left, JqArray right, Stack<IEnumerator<(JqValue? Left, JqValue? Right)>> open)
    {
        return left.Elements.Count == right.Elements.Count
            && Open(left.Elements.Zip(right.Elements, (a, b) => ((JqValue?)a, (JqValue?)b)), open);
    }

    private static bool Open(IEnumerable<(JqValue? Left, JqValue? Right)> pairs, Stack<IEnumerator<(JqValue? Left, JqValue? Right)>> open)
    {
        open.Push(pairs.GetEnumerator());
        return true;
    }

    private static IEnumerable<(JqValue? Left, JqValue? Right)> Members(JqObject left, JqObject right)
    {
        IEnumerable<(JqValue? Left, JqValue? Right)> members = left.Keys.Select(key =>
        {
            left.TryGetValue(key, out JqValue? member);
            return right.TryGetValue(key, out JqValue? other) ? (member, other) : (null, null);
        });
        return members.Concat(Enumerable.Repeat(((JqValue?)null, (JqValue?)null), left.Count == right.Count ? 0 : 1));
    }

    // Not-a-number equals nothing, itself included.
    private static bool AreEqualScalars(JqValue left, JqValue right) => left switch
    {
        JqNumber number => number.Value == ((JqNumber)right).Value,
        JqString text => string.Equals(text.Value, ((JqString)right).Value, StringComparison.Ordinal),
        JqBoolean boolean => boolean.Value == ((JqBoolean)right).Value,
        _ => true,
    };
}
