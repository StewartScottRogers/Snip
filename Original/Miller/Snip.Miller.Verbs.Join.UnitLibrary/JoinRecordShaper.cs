using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>
/// Shapes join's output records as mlr 6.24.0 does: a pair of left and right records, and an
/// unpaired record with its join fields renamed to the output names and its other fields prefixed.
/// </summary>
/// <param name="options">The join's options.</param>
internal sealed class JoinRecordShaper(JoinOptions options)
{
    private readonly HashSet<string> leftJoinFieldNameSet = new(options.LeftJoinFieldNames, StringComparer.Ordinal);
    private readonly HashSet<string> rightJoinFieldNameSet = new(options.RightJoinFieldNames, StringComparer.Ordinal);
    private readonly HashSet<string>? leftKeepFieldNameSet = options.LeftKeepFieldNames is null
        ? null
        : new(options.LeftKeepFieldNames.Concat(options.LeftJoinFieldNames), StringComparer.Ordinal);

    /// <summary>Keeps only the <c>--lk</c> fields of a left record, the left join fields among them; every field without <c>--lk</c>.</summary>
    /// <param name="left">The left record as read.</param>
    /// <returns>The left record join works with.</returns>
    internal MillerMap KeepLeftFields(MillerMap left)
    {
        if (this.leftKeepFieldNameSet is null)
        {
            return left;
        }

        MillerMap kept = new();
        foreach (KeyValuePair<string, MillerValue> field in left.Where(field => this.leftKeepFieldNameSet.Contains(field.Key)))
        {
            kept.Put(field.Key, field.Value);
        }

        return kept;
    }

    /// <summary>
    /// Makes a paired record: the output join fields from the left record, then the left record's
    /// other fields with the left prefix, then the right record's other fields with its file's prefix.
    /// </summary>
    /// <param name="left">The left record.</param>
    /// <param name="right">The right record.</param>
    /// <param name="rightContext">Where the right record sits, which picks its prefix.</param>
    /// <returns>A new record that shares no map with either.</returns>
    internal MillerMap Pair(MillerMap left, MillerMap right, RecordContext rightContext)
    {
        MillerMap paired = new();
        for (int i = 0; i < options.LeftJoinFieldNames.Count; i++)
        {
            MillerValue value = left.Get(options.LeftJoinFieldNames[i]);
            if (value.Kind != MillerValueKind.Absent)
            {
                paired.Put(options.OutputJoinFieldNames[i], value.DeepCopy());
            }
        }

        PutOthers(paired, left, this.leftJoinFieldNameSet, options.LeftPrefix);
        PutOthers(paired, right, this.rightJoinFieldNameSet, this.RightPrefixFor(rightContext.FileNumber));
        return paired;
    }

    /// <summary>Shapes an unpaired left record.</summary>
    /// <param name="left">The left record.</param>
    /// <returns>The record to emit.</returns>
    internal MillerMap LeftUnpaired(MillerMap left) => this.Unpaired(left, options.LeftJoinFieldNames, options.LeftPrefix);

    /// <summary>Shapes an unpaired right record.</summary>
    /// <param name="right">The right record.</param>
    /// <param name="rightContext">Where the right record sits, which picks its prefix.</param>
    /// <returns>The record to emit.</returns>
    internal MillerMap RightUnpaired(MillerMap right, RecordContext rightContext) =>
        this.Unpaired(right, options.RightJoinFieldNames, this.RightPrefixFor(rightContext.FileNumber));

    /// <summary>Gives the prefix for a right file's non-join fields: by file number from 1, the last for every later file, and file 1's for a generated record's file 0.</summary>
    /// <param name="fileNumber">The right record's file number.</param>
    /// <returns>The prefix, empty when none was given.</returns>
    internal string RightPrefixFor(long fileNumber)
    {
        if (options.RightPrefixes.Count == 0)
        {
            return string.Empty;
        }

        long clamped = Math.Min(Math.Max(fileNumber, 1), options.RightPrefixes.Count);
        return options.RightPrefixes[(int)clamped - 1];
    }

    private static void PutOthers(MillerMap destination, MillerMap source, HashSet<string> joinFieldNames, string prefix)
    {
        foreach (KeyValuePair<string, MillerValue> field in source.Where(field => !joinFieldNames.Contains(field.Key)))
        {
            destination.Put(prefix + field.Key, field.Value.DeepCopy());
        }
    }

    private MillerMap Unpaired(MillerMap record, IReadOnlyList<string> joinFieldNames, string prefix)
    {
        Dictionary<string, string> outputNames = this.OutputNamesFor(joinFieldNames);
        if (prefix.Length == 0 && outputNames.All(pair => pair.Key == pair.Value))
        {
            return record;
        }

        MillerMap shaped = new();
        foreach (KeyValuePair<string, MillerValue> field in record)
        {
            string name = outputNames.TryGetValue(field.Key, out string? outputName) ? outputName : prefix + field.Key;
            shaped.Put(name, field.Value);
        }

        return shaped;
    }

    private Dictionary<string, string> OutputNamesFor(IReadOnlyList<string> joinFieldNames)
    {
        Dictionary<string, string> outputNames = new(StringComparer.Ordinal);
        for (int i = 0; i < joinFieldNames.Count; i++)
        {
            outputNames[joinFieldNames[i]] = options.OutputJoinFieldNames[i];
        }

        return outputNames;
    }
}
