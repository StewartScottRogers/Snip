namespace Snip.Miller.Verbs.Reshape;

/// <summary>
/// The separator names <c>nest</c>'s <c>--nested-fs</c> and <c>--nested-ps</c> accept, as Go's
/// <c>cli.SeparatorFromArg</c> maps them. The values are taken as written in Miller's table, so
/// <c>tab</c> is the two characters <c>\t</c>, as mlr 6.24.0 splits on them.
/// </summary>
internal static class NestSeparators
{
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal)
    {
        ["ascii_esc"] = "\\x1b",
        ["ascii_etx"] = "\\x03",
        ["ascii_fs"] = "\\x1c",
        ["ascii_gs"] = "\\x1d",
        ["ascii_null"] = "\\x00",
        ["ascii_rs"] = "\\x1e",
        ["ascii_soh"] = "\\x01",
        ["ascii_stx"] = "\\x02",
        ["ascii_us"] = "\\x1f",
        ["asv_fs"] = "\\x1f",
        ["asv_rs"] = "\\x1e",
        ["colon"] = ":",
        ["comma"] = ",",
        ["cr"] = "\\r",
        ["crcr"] = "\\r\\r",
        ["crlf"] = "\\r\\n",
        ["crlfcrlf"] = "\\r\\n\\r\\n",
        ["equals"] = "=",
        ["lf"] = "\\n",
        ["lflf"] = "\\n\\n",
        ["newline"] = "\\n",
        ["pipe"] = "|",
        ["semicolon"] = ";",
        ["slash"] = "/",
        ["space"] = " ",
        ["tab"] = "\\t",
        ["usv_fs"] = "\\xe2\\x90\\x9f",
        ["usv_rs"] = "\\xe2\\x90\\x9e",
    };

    /// <summary>Maps a separator name to its value; any other text is the separator itself.</summary>
    /// <param name="argument">The flag's value.</param>
    /// <returns>The separator.</returns>
    public static string FromArgument(string argument) => Names.TryGetValue(argument, out string? separator) ? separator : argument;
}
