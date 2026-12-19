namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// Buckets grouped two levels deep, as <c>reshape -s</c> and <c>nest --implode --across-records</c>
/// group records: first by the joined field names, then by the joined values, each level in
/// first-seen order.
/// </summary>
/// <typeparam name="TBucket">What each group holds.</typeparam>
internal sealed class OrderedGroups<TBucket>
{
    private readonly List<string> nameKeys = [];
    private readonly Dictionary<string, (List<string> ValueKeys, Dictionary<string, TBucket> Buckets)> byNames = new(StringComparer.Ordinal);

    /// <summary>Gets the bucket for the two keys, making it when it is new.</summary>
    /// <param name="namesKey">The joined field names.</param>
    /// <param name="valuesKey">The joined values.</param>
    /// <param name="makeBucket">Makes a new bucket.</param>
    /// <returns>The bucket.</returns>
    public TBucket GetOrAdd(string namesKey, string valuesKey, Func<TBucket> makeBucket)
    {
        if (!this.byNames.TryGetValue(namesKey, out (List<string> ValueKeys, Dictionary<string, TBucket> Buckets) level))
        {
            level = ([], new Dictionary<string, TBucket>(StringComparer.Ordinal));
            this.byNames.Add(namesKey, level);
            this.nameKeys.Add(namesKey);
        }

        if (!level.Buckets.TryGetValue(valuesKey, out TBucket? bucket))
        {
            bucket = makeBucket();
            level.Buckets.Add(valuesKey, bucket);
            level.ValueKeys.Add(valuesKey);
        }

        return bucket;
    }

    /// <summary>Gives every bucket, grouped by names and then by values, each in first-seen order.</summary>
    /// <returns>The buckets.</returns>
    public IEnumerable<TBucket> All() =>
        this.nameKeys.SelectMany(namesKey => this.byNames[namesKey].ValueKeys.Select(valuesKey => this.byNames[namesKey].Buckets[valuesKey]));
}
