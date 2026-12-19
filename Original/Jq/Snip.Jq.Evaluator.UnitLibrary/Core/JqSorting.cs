using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq-1.8.2's <c>jv_sort</c>, <c>jv_group</c>, <c>jv_unique</c> and builtin.c's <c>minmax_by</c>: values ordered,
/// grouped, deduplicated or picked by a parallel array of keys in jq's order. The sort is a stable merge sort, so
/// keys that never compare equal (NaN) keep a defined order, as jq's do.
/// </summary>
internal static class JqSorting
{
    private const string NotBothArrays = "cannot be sorted, as they are not both arrays";

    /// <summary>Gets the values ordered by their keys, ties kept in input order.</summary>
    public static JqArray Sort(JqValue values, JqValue keys) => new(SortedPairs(values, keys).Select(pair => pair.Value));

    /// <summary>Gets the values in groups of equal keys, the groups in key order.</summary>
    public static JqArray Group(JqValue values, JqValue keys)
    {
        List<JqValue> groups = [];
        List<JqValue>? group = null;
        JqValue? groupKey = null;
        foreach ((JqValue value, JqValue key) in SortedPairs(values, keys))
        {
            if (groupKey is null || !JqValueOrder.AreEqual(groupKey, key))
            {
                AddGroup(groups, group);
                group = [];
                groupKey = key;
            }

            group!.Add(value);
        }

        AddGroup(groups, group);
        return new JqArray(groups);
    }

    /// <summary>Gets the first value of each run of equal keys, in key order.</summary>
    public static JqArray Unique(JqValue values, JqValue keys)
    {
        List<JqValue> kept = [];
        JqValue? keptKey = null;
        foreach ((JqValue value, JqValue key) in SortedPairs(values, keys))
        {
            if (keptKey is null || !JqValueOrder.AreEqual(keptKey, key))
            {
                kept.Add(value);
                keptKey = key;
            }
        }

        return new JqArray(kept);
    }

    /// <summary>
    /// Gets the value with the least key (the first of equals) or the greatest key (the last of equals); <c>null</c>
    /// for no values.
    /// </summary>
    public static JqValue Extreme(JqValue values, JqValue keys, bool least)
    {
        if (values is not JqArray valueArray || keys is not JqArray keyArray)
        {
            throw JqTypeErrors.For(values, keys, "cannot be iterated over");
        }

        if (valueArray.Elements.Count != keyArray.Elements.Count)
        {
            throw JqTypeErrors.For(values, keys, "have wrong length");
        }

        return valueArray.Elements.Count == 0 ? JqValue.Null : valueArray.Elements[ExtremeIndex(keyArray, least)];
    }

    private static int ExtremeIndex(JqArray keys, bool least)
    {
        int best = 0;
        for (int index = 1; index < keys.Elements.Count; index++)
        {
            bool before = JqValueOrder.Compare(keys.Elements[index], keys.Elements[best]) < 0;
            best = before == least ? index : best;
        }

        return best;
    }

    private static void AddGroup(List<JqValue> groups, List<JqValue>? group)
    {
        if (group is not null)
        {
            groups.Add(new JqArray(group));
        }
    }

    private static (JqValue Value, JqValue Key)[] SortedPairs(JqValue values, JqValue keys)
    {
        if (values is not JqArray valueArray || keys is not JqArray keyArray || valueArray.Elements.Count != keyArray.Elements.Count)
        {
            throw JqTypeErrors.For(values, keys, NotBothArrays);
        }

        (JqValue Value, JqValue Key)[] pairs = [.. valueArray.Elements.Zip(keyArray.Elements)];
        MergeSort(pairs, new (JqValue, JqValue)[pairs.Length], 0, pairs.Length);
        return pairs;
    }

    private static void MergeSort((JqValue Value, JqValue Key)[] pairs, (JqValue Value, JqValue Key)[] scratch, int start, int end)
    {
        if (end - start < 2)
        {
            return;
        }

        int middle = start + ((end - start) / 2);
        MergeSort(pairs, scratch, start, middle);
        MergeSort(pairs, scratch, middle, end);
        Merge(pairs, scratch, start, middle, end);
    }

    private static void Merge((JqValue Value, JqValue Key)[] pairs, (JqValue Value, JqValue Key)[] scratch, int start, int middle, int end)
    {
        int left = start;
        int right = middle;
        for (int target = start; target < end; target++)
        {
            bool takeLeft = right == end || (left < middle && JqValueOrder.Compare(pairs[left].Key, pairs[right].Key) <= 0);
            scratch[target] = takeLeft ? pairs[left++] : pairs[right++];
        }

        Array.Copy(scratch, start, pairs, start, end - start);
    }
}
