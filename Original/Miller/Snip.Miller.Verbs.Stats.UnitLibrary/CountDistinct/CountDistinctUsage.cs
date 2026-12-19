namespace Snip.Miller.Verbs.Stats.CountDistinct;

/// <summary>What <c>mlr count-distinct --help</c> prints, measured from mlr 6.24.0.</summary>
internal static class CountDistinctUsage
{
    /// <summary>The usage text, byte for byte.</summary>
    public const string Text = ""
        + "Usage: mlr count-distinct [options]\n"
        + "Prints number of records having distinct values for specified field names.\n"
        + "Same as uniq -c.\n"
        + "\n"
        + "Options:\n"
        + "-f {a,b,c} Field names for distinct count (synonym for -g).\n"
        + "-g {a,b,c} Field names for distinct count.\n"
        + "-x {a,b,c} Field names to exclude for distinct count; use each record's other\n"
        + "           fields instead.\n"
        + "-n         Show only the number of distinct values. Not compatible with -u.\n"
        + "-o {name}  Field name for output count. Default \"count\". Ignored with -u.\n"
        + "-u         Do unlashed counts for multiple field names. With -f a,b and without\n"
        + "           -u, computes counts for distinct combinations of a and b field\n"
        + "           values. With -f a,b and with -u, computes counts for distinct a field\n"
        + "           values and counts for distinct b field values separately.\n"
        + "-h|--help  Show this message.\n";
}
