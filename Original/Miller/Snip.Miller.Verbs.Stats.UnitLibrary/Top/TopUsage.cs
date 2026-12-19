namespace Snip.Miller.Verbs.Stats.Top;

/// <summary>What <c>mlr top --help</c> prints, measured from mlr 6.24.0.</summary>
internal static class TopUsage
{
    /// <summary>The usage text, byte for byte.</summary>
    public const string Text = ""
        + "Usage: mlr top [options]\n"
        + "Options:\n"
        + "-f {a,b,c} Value-field names for top counts.\n"
        + "-g {d,e,f} Optional group-by-field names for top counts.\n"
        + "-n {count} How many records to print per category; default 1.\n"
        + "-a         Print all fields for top-value records; default is to print only\n"
        + "           value and group-by fields. Requires a single value-field name only.\n"
        + "--max      Print top largest values. This is the default.\n"
        + "--min      Print top smallest values; default is top largest values.\n"
        + "-F         Keep top values as floats even if they look like integers (ignored in\n"
        + "           Miller 6, kept for backward compatibility).\n"
        + "-o {name}  Field name for output indices. Default \"top_idx\". Ignored if -a is\n"
        + "           used.\n"
        + "-h|--help  Show this message.\n"
        + "Prints the n records with smallest/largest values at specified fields,\n"
        + "optionally by category. If -a is given, then the top records are emitted\n"
        + "with the same fields as they appeared in the input. Without -a, only fields\n"
        + "from -f, fields from -g, and the top-index field are emitted. For more information\n"
        + "please see https://miller.readthedocs.io/en/latest/reference-verbs#top\n";
}
