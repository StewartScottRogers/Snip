namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Miller's <c>count</c>, <c>null_count</c>, <c>distinct_count</c>, <c>mode</c> and <c>antimode</c> over an array or a map.</summary>
internal static class CountingFunctions
{
    /// <summary>Adds the counting functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        registry.Register("count", StatsCollection.OverElements((elements, _) => MillerValue.FromInt(elements.Count)));
        registry.Register("null_count", StatsCollection.OverElements((elements, _) => MillerValue.FromInt(elements.Count(element => element.Kind is MillerValueKind.Empty or MillerValueKind.Null))));
        registry.Register("distinct_count", StatsCollection.OverElements((elements, _) => MillerValue.FromInt(elements.Select(MillerValueString.OriginalKeyOf).Distinct(StringComparer.Ordinal).Count())));
        registry.Register("mode", StatsCollection.OverElements((elements, _) => ModeOrAntimode(elements, preferMore: true)));
        registry.Register("antimode", StatsCollection.OverElements((elements, _) => ModeOrAntimode(elements, preferMore: false)));
    }

    /// <summary>
    /// Gives the first-seen value of the most (or least) frequent text, as Go's
    /// <c>bif_mode_or_antimode</c> does: values are grouped by their text, and a tie keeps the earlier one.
    /// </summary>
    private static MillerValue ModeOrAntimode(IReadOnlyList<MillerValue> elements, bool preferMore)
    {
        if (elements.Count == 0)
        {
            return MillerValue.Empty;
        }

        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        List<(string Text, MillerValue Representative)> firstSeen = [];
        foreach (MillerValue element in elements)
        {
            string text = MillerValueString.OriginalKeyOf(element);
            if (!counts.TryAdd(text, 1))
            {
                counts[text]++;
                continue;
            }

            firstSeen.Add((text, element));
        }

        return PickByCount(counts, firstSeen, preferMore);
    }

    private static MillerValue PickByCount(Dictionary<string, int> counts, List<(string Text, MillerValue Representative)> firstSeen, bool preferMore)
    {
        (string Text, MillerValue Representative) best = firstSeen[0];
        foreach ((string Text, MillerValue Representative) candidate in firstSeen)
        {
            int difference = counts[candidate.Text] - counts[best.Text];
            if (preferMore ? difference > 0 : difference < 0)
            {
                best = candidate;
            }
        }

        return best.Representative.DeepCopy();
    }
}
