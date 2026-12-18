using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>RANGE</c> opcode, behind the bytecoded builtin <c>range(start; end)</c>: start itself, then start + 1, ...,
/// while the value is below end; lazily, so a bound of NaN or infinity counts for ever, as jq does.
/// </summary>
internal static class JqRange
{
    /// <summary>Gets the values from start up to below end, one apart.</summary>
    public static IEnumerable<JqValue> Count(JqValue start, JqValue end)
    {
        if (start is not JqNumber first || end is not JqNumber last)
        {
            throw new JqError("Range bounds must be numeric");
        }

        return CountFrom(first, last.Value);
    }

    private static IEnumerable<JqValue> CountFrom(JqNumber first, double end)
    {
        JqNumber current = first;
        while (!(current.Value >= end))
        {
            yield return current;
            current = new JqNumber(current.Value + 1);
        }
    }
}
