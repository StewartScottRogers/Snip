using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq's <c>jv_identical</c>, which path tracking uses to tell the value at a path from an equal value made anew:
/// the same instance, or two computed numbers (numbers without a literal) with the same bits. A number read from
/// text or written in the program is identical only to itself, so <c>{"a":1} | path(.a | 1)</c> is an invalid path.
/// </summary>
internal static class JqValueIdentity
{
    /// <summary>Gets whether two values are identical as jq-1.8.2 judges it.</summary>
    public static bool AreIdentical(JqValue left, JqValue right)
    {
        return ReferenceEquals(left, right) || AreSameComputedNumber(left, right);
    }

    private static bool AreSameComputedNumber(JqValue left, JqValue right)
    {
        return left is JqNumber { Literal: null } a
            && right is JqNumber { Literal: null } b
            && BitConverter.DoubleToInt64Bits(a.Value) == BitConverter.DoubleToInt64Bits(b.Value);
    }
}
