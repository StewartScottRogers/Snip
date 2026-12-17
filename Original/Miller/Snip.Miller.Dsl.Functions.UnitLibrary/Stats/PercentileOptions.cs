namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>
/// The options map of Miller's <c>median</c>, <c>percentile</c> and <c>percentiles</c>:
/// <c>array_is_sorted</c> (<c>ais</c>), <c>interpolate_linearly</c> (<c>il</c>) and
/// <c>output_array_not_map</c> (<c>oa</c>), each a boolean; any other key is ignored.
/// </summary>
/// <param name="ArrayIsSorted">Whether the collection is an array already in order, so it is not sorted.</param>
/// <param name="InterpolateLinearly">Whether a percentile between two elements is interpolated.</param>
/// <param name="OutputArrayNotMap">Whether <c>percentiles</c> gives an array rather than a map keyed by percentile.</param>
internal sealed record PercentileOptions(bool ArrayIsSorted, bool InterpolateLinearly, bool OutputArrayNotMap)
{
    private static readonly Dictionary<string, int> FlagIndexes = new(StringComparer.Ordinal)
    {
        ["array_is_sorted"] = 0,
        ["ais"] = 0,
        ["interpolate_linearly"] = 1,
        ["il"] = 1,
        ["output_array_not_map"] = 2,
        ["oa"] = 2,
    };

    /// <summary>Reads the options argument, if the call has one.</summary>
    /// <param name="options">The options argument, or <see langword="null"/> when the call has none.</param>
    /// <param name="parsed">The options, or all false when <paramref name="options"/> is not valid.</param>
    /// <returns><see langword="false"/> when <paramref name="options"/> is not a map or a known key's value is not a boolean.</returns>
    public static bool TryParse(MillerValue? options, out PercentileOptions parsed)
    {
        bool[] flags = new bool[3];
        parsed = new PercentileOptions(false, false, false);
        if (options is null)
        {
            return true;
        }

        if (options.Kind != MillerValueKind.Map)
        {
            return false;
        }

        foreach (KeyValuePair<string, MillerValue> option in options.MapValue)
        {
            if (!FlagIndexes.TryGetValue(option.Key, out int index))
            {
                continue;
            }

            if (option.Value.Kind != MillerValueKind.Boolean)
            {
                return false;
            }

            flags[index] = option.Value.BooleanValue;
        }

        parsed = new PercentileOptions(flags[0], flags[1], flags[2]);
        return true;
    }
}
