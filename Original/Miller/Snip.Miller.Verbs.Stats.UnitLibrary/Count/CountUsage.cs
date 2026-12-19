namespace Snip.Miller.Verbs.Stats.Count;

/// <summary>What <c>mlr count --help</c> prints, measured from mlr 6.24.0.</summary>
internal static class CountUsage
{
    /// <summary>The usage text, byte for byte.</summary>
    public const string Text = ""
        + "Usage: mlr count [options]\n"
        + "Prints number of records, optionally grouped by distinct values for specified field names.\n"
        + "Options:\n"
        + "-g {a,b,c} Optional group-by-field names for counts, e.g. a,b,c\n"
        + "-n         Show only the number of distinct values. Not interesting without -g.\n"
        + "-o {name}  Field name for output-count. Default \"count\".\n"
        + "-h|--help  Show this message.\n";
}
