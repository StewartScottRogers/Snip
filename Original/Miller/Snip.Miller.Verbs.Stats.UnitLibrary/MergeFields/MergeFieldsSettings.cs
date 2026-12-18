using System.Text.RegularExpressions;

namespace Snip.Miller.Verbs.Stats.MergeFields;

/// <summary>What <c>mlr merge-fields</c>'s flags asked for.</summary>
/// <param name="AccumulatorNames">The accumulators (<c>-a</c>).</param>
/// <param name="ValueFieldNames">The field names (<c>-f</c>), or the regexes' texts.</param>
/// <param name="Regexes">The value-field names compiled as regexes, as Miller compiles them in every mode.</param>
/// <param name="OutputFieldBasename">The output fields' basename (<c>-o</c>).</param>
/// <param name="Mode">How fields are chosen.</param>
/// <param name="Interpolate">Whether percentiles interpolate (<c>-i</c>).</param>
/// <param name="KeepInputFields">Whether the merged fields stay in the record (<c>-k</c>).</param>
internal sealed record MergeFieldsSettings(
    IReadOnlyList<string> AccumulatorNames,
    IReadOnlyList<string> ValueFieldNames,
    IReadOnlyList<Regex> Regexes,
    string OutputFieldBasename,
    MergeMode Mode,
    bool Interpolate,
    bool KeepInputFields);
