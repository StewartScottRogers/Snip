namespace Snip.Diff;

/// <summary>
/// Pairs the names of two directories, in the order of the names' characters. With <c>--ignore-file-name-case</c> the order is
/// that of the names in small letters, and names that differ in case alone are paired: the same name first, then the others in
/// order.
/// </summary>
/// <param name="ignoreCase">Whether case is ignored.</param>
internal sealed class DirectoryNames(bool ignoreCase)
{
    /// <summary>What a name is ordered and matched by.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The key.</returns>
    public string Key(string name) => ignoreCase ? name.ToLowerInvariant() : name;

    /// <summary>Pairs two directories' names.</summary>
    /// <param name="old">The first directory's names.</param>
    /// <param name="new">The second directory's names.</param>
    /// <returns>Each pair, or one name and <see langword="null"/>.</returns>
    public List<(string? Old, string? New)> Pair(IEnumerable<string> old, IEnumerable<string> @new)
    {
        SortedDictionary<string, (SortedSet<string> Old, SortedSet<string> New)> keys = new(StringComparer.Ordinal);
        foreach (string name in old)
        {
            Group(keys, name).Old.Add(name);
        }

        foreach (string name in @new)
        {
            Group(keys, name).New.Add(name);
        }

        return [.. keys.Values.SelectMany(group => PairGroup(group.Old, group.New))];
    }

    private (SortedSet<string> Old, SortedSet<string> New) Group(
        SortedDictionary<string, (SortedSet<string> Old, SortedSet<string> New)> keys,
        string name)
    {
        string key = Key(name);
        if (!keys.TryGetValue(key, out (SortedSet<string> Old, SortedSet<string> New) group))
        {
            group = (new SortedSet<string>(StringComparer.Ordinal), new SortedSet<string>(StringComparer.Ordinal));
            keys.Add(key, group);
        }

        return group;
    }

    private static IEnumerable<(string? Old, string? New)> PairGroup(SortedSet<string> old, SortedSet<string> @new)
    {
        string[] same = [.. old.Where(@new.Contains)];
        string[] oldLeft = [.. old.Except(same)];
        string[] newLeft = [.. @new.Except(same)];
        return same.Select(name => ((string?)name, (string?)name))
            .Concat(Enumerable.Range(0, Math.Max(oldLeft.Length, newLeft.Length))
                .Select(index => (oldLeft.ElementAtOrDefault(index), newLeft.ElementAtOrDefault(index))));
    }
}
