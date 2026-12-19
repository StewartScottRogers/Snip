using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>reorder</c>'s record transformer.</summary>
/// <param name="fieldNames">The names to move.</param>
/// <param name="regexes">The names as regexes (<c>-r</c>), or <see langword="null"/> for plain names.</param>
/// <param name="putAfter">Whether fields go at the end, or after the center field.</param>
/// <param name="centerFieldName">The field to put them before or after, empty for the start or end.</param>
internal sealed class ReorderTransformer(IReadOnlyList<string> fieldNames, IReadOnlyList<Regex>? regexes, bool putAfter, string centerFieldName) : IRecordTransformer
{
    private readonly HashSet<string> fieldNameSet = new(fieldNames, StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        if (centerFieldName.Length > 0)
        {
            sink.Emit(record.Contains(centerFieldName) ? this.AroundCenter(record) : record);
            return;
        }

        sink.Emit(regexes is null ? this.ToEdge(record) : this.ToEdgeByRegex(record, regexes));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private MillerMap ToEdge(MillerMap record)
    {
        foreach (string name in putAfter ? fieldNames : fieldNames.Reverse())
        {
            MillerValue value = record.Get(name);
            if (record.Remove(name))
            {
                if (putAfter)
                {
                    record.Put(name, value);
                }
                else
                {
                    record.PutAtStart(name, value);
                }
            }
        }

        return record;
    }

    private MillerMap ToEdgeByRegex(MillerMap record, IReadOnlyList<Regex> compiled)
    {
        List<string> matching = MatchingNames(record, compiled, excluded: null);
        IEnumerable<string> rest = record.Names.Where(name => !matching.Contains(name));
        return Rebuild(record, putAfter ? rest.Concat(matching) : matching.Concat(rest));
    }

    private MillerMap AroundCenter(MillerMap record)
    {
        List<string> moving = regexes is null ? [.. fieldNames.Where(record.Contains)] : MatchingNames(record, regexes, centerFieldName);
        HashSet<string> movingSet = regexes is null ? this.fieldNameSet : new(moving, StringComparer.Ordinal);
        return Rebuild(record, record.Names.SelectMany(name => this.PlaceAroundCenter(name, moving, movingSet)));
    }

    /// <summary>Gives where one of the record's fields goes: the center with the moving fields beside it, nothing for a moving field, or itself.</summary>
    private IEnumerable<string> PlaceAroundCenter(string name, List<string> moving, HashSet<string> movingSet)
    {
        if (name == centerFieldName)
        {
            return putAfter ? [name, .. moving] : [.. moving, name];
        }

        return movingSet.Contains(name) ? [] : [name];
    }

    private static List<string> MatchingNames(MillerMap record, IReadOnlyList<Regex> compiled, string? excluded)
    {
        List<string> matching = [];
        foreach (Regex regex in compiled)
        {
            matching.AddRange(record.Names.Where(name => name != excluded && !matching.Contains(name) && regex.IsMatch(name)).ToList());
        }

        return matching;
    }

    private static MillerMap Rebuild(MillerMap record, IEnumerable<string> order)
    {
        MillerMap result = new();
        foreach (string name in order)
        {
            result.Put(name, record.Get(name));
        }

        return result;
    }
}
