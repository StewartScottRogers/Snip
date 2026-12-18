using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary><c>cut</c>'s record transformer.</summary>
/// <param name="fieldNames">The names given with <c>-f</c>.</param>
/// <param name="argumentOrder">Whether kept fields follow the order of <c>-f</c> (<c>-o</c>).</param>
/// <param name="complement">Whether the named fields are dropped (<c>-x</c>).</param>
/// <param name="regexes">The names as regexes (<c>-r</c>), or <see langword="null"/> for plain names.</param>
internal sealed class CutTransformer(IReadOnlyList<string> fieldNames, bool argumentOrder, bool complement, IReadOnlyList<Regex>? regexes) : IRecordTransformer
{
    private readonly HashSet<string> fieldNameSet = new(fieldNames, StringComparer.Ordinal);

    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        sink.Emit(regexes is not null ? this.CutByRegex(record, regexes) : this.CutByName(record));
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private MillerMap CutByName(MillerMap record)
    {
        if (complement)
        {
            foreach (string name in fieldNames)
            {
                record.Remove(name);
            }

            return record;
        }

        MillerMap kept = new();
        IEnumerable<string> names = argumentOrder ? fieldNames.Where(record.Contains) : record.Names.Where(this.fieldNameSet.Contains);
        foreach (string name in names)
        {
            kept.Put(name, record.Get(name));
        }

        return kept;
    }

    private MillerMap CutByRegex(MillerMap record, IReadOnlyList<Regex> compiled)
    {
        List<(int RegexIndex, string Name)> kept = [];
        foreach (string name in record.Names)
        {
            int regexIndex = IndexOfFirstMatch(compiled, name);
            if (regexIndex >= 0 != complement)
            {
                kept.Add((regexIndex, name));
            }
        }

        IEnumerable<(int RegexIndex, string Name)> ordered = argumentOrder ? kept.OrderBy(entry => entry.RegexIndex) : kept;
        MillerMap result = new();
        foreach ((int _, string name) in ordered)
        {
            result.Put(name, record.Get(name));
        }

        return result;
    }

    private static int IndexOfFirstMatch(IReadOnlyList<Regex> compiled, string name)
    {
        for (int i = 0; i < compiled.Count; i++)
        {
            if (compiled[i].IsMatch(name))
            {
                return i;
            }
        }

        return -1;
    }
}
