namespace Snip.Miller.Records;

/// <summary>The absent value where mlr 6.24.0 needs a text for it: on its own it is written <see cref="Text"/>, and JSON has no text for one.</summary>
public static class MillerAbsentValues
{
    /// <summary>What mlr writes for an absent that is not inside a map or an array.</summary>
    public const string Text = "(absent)";

    /// <summary>Tells whether a value is an absent, or a map or an array that holds one, however deep: the values still to look at are on the heap.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Whether there is one.</returns>
    public static bool IsIn(MillerValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Stack<MillerValue> waiting = new([value]);
        while (waiting.TryPop(out MillerValue? next))
        {
            if (next.Kind == MillerValueKind.Absent)
            {
                return true;
            }

            foreach (MillerValue child in ChildrenOf(next))
            {
                waiting.Push(child);
            }
        }

        return false;
    }

    private static IEnumerable<MillerValue> ChildrenOf(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Map => value.MapValue.Select(field => field.Value),
        MillerValueKind.Array => value.ArrayValue,
        _ => [],
    };
}
