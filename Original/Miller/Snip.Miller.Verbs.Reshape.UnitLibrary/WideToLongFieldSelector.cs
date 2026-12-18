using System.Text.RegularExpressions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Which fields <c>reshape</c>'s wide-to-long pivots: those named by <c>-i</c>, in that order, or those matching a <c>-r</c> regex, in record order.</summary>
internal sealed class WideToLongFieldSelector
{
    private readonly IReadOnlyList<string>? fieldNames;
    private readonly IReadOnlyList<Regex> regexes;

    private WideToLongFieldSelector(IReadOnlyList<string>? fieldNames, IReadOnlyList<Regex> regexes)
    {
        this.fieldNames = fieldNames;
        this.regexes = regexes;
    }

    /// <summary>Selects the fields named by <c>-i</c>.</summary>
    /// <param name="fieldNames">The names.</param>
    /// <returns>The selector.</returns>
    public static WideToLongFieldSelector ByName(IReadOnlyList<string> fieldNames) => new(fieldNames, []);

    /// <summary>Selects the fields any <c>-r</c> regex matches.</summary>
    /// <param name="regexes">The regexes.</param>
    /// <returns>The selector.</returns>
    public static WideToLongFieldSelector ByRegex(IReadOnlyList<Regex> regexes) => new(null, regexes);

    /// <summary>Gives the names of the record's fields to pivot, each once.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The names, in pivot order.</returns>
    public IReadOnlyList<string> Select(MillerMap record)
    {
        IEnumerable<string> selected = this.fieldNames is null
            ? record.Names.Where(name => this.regexes.Any(regex => regex.IsMatch(name)))
            : this.fieldNames.Where(record.Contains);
        return selected.Distinct(StringComparer.Ordinal).ToArray();
    }
}
