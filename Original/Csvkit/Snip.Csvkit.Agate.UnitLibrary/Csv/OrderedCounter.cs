namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// A Python <c>dict</c> of counts as <c>csv.Sniffer</c> keeps them: keys stay in first-counted order, and
/// <c>max(counts, key=counts.get)</c> picks the first key with the highest count.
/// </summary>
internal sealed class OrderedCounter
{
    private readonly List<string> keys = [];
    private readonly Dictionary<string, int> counts = new(StringComparer.Ordinal);

    /// <summary>Gets a value indicating whether any key has been counted.</summary>
    public bool Any => keys.Count > 0;

    /// <summary>Adds one to <paramref name="key"/>'s count.</summary>
    /// <param name="key">The key.</param>
    public void Increment(string key)
    {
        if (counts.TryGetValue(key, out int count))
        {
            counts[key] = count + 1;
        }
        else
        {
            keys.Add(key);
            counts[key] = 1;
        }
    }

    /// <summary>Gets <paramref name="key"/>'s count.</summary>
    /// <param name="key">A counted key.</param>
    /// <returns>The count.</returns>
    public int CountOf(string key) => counts[key];

    /// <summary>Gets the first key, in counting order, with the highest count.</summary>
    /// <returns>The key.</returns>
    public string MaxKey()
    {
        string best = keys[0];
        foreach (string key in keys)
        {
            if (counts[key] > counts[best])
            {
                best = key;
            }
        }

        return best;
    }
}
