using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// jq-1.8.2's <c>parse_slice</c>, which assigning to and deleting a slice use: a <c>{"start", "end"}</c> key read
/// against a length, the start rounded down and the end rounded up, both clamped into the sequence. A missing bound
/// is an error, a null one the sequence's start or end.
/// </summary>
internal static class JqSliceBounds
{
    /// <summary>Gets the first position a slice key covers and the position after its last.</summary>
    public static (int Start, int End) Parse(int length, JqObject slice)
    {
        slice.TryGetValue("start", out JqValue? from);
        slice.TryGetValue("end", out JqValue? to);
        if (!IsBound(from) || !IsBound(to))
        {
            throw new Engine.JqError("Array/string slice indices must be integers");
        }

        int start = Start(length, from is JqNumber a ? a.Value : 0);
        return (start, End(length, start, to is JqNumber b ? b.Value : length));
    }

    private static bool IsBound([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] JqValue? value) => value is JqNumber or JqNull;

    private static int Start(int length, double start)
    {
        start = double.IsNaN(start) ? 0 : start;
        start = start < 0 ? start + length : start;
        return (int)Math.Clamp(start, 0, length);
    }

    private static int End(int length, int start, double end)
    {
        end = double.IsNaN(end) ? length : end;
        end = end < 0 ? end + length : end;
        end = end < 0 ? start : end;
        int whole = (int)Math.Min(end, length);
        whole += whole < length && whole < end ? 1 : 0;
        return Math.Max(whole, start);
    }
}
