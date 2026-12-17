namespace Snip.Miller.Options;

/// <summary>Miller's separator names (<c>--ifs semicolon</c>) and separator regex names (<c>--ifs-regex spaces</c>).</summary>
internal static class MillerSeparatorNames
{
    private static readonly Dictionary<string, string> Separators = new(StringComparer.Ordinal)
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
        ["asv_fs"] = AsvFs,
        ["asv_rs"] = AsvRs,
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
        ["usv_fs"] = UsvFs,
        ["usv_rs"] = UsvRs,
    };

    private static readonly Dictionary<string, string> Regexes = new(StringComparer.Ordinal)
    {
        ["spaces"] = "( )+",
        ["tabs"] = "(\\t)+",
        ["whitespace"] = "([ \\t])+",
    };

    /// <summary>The ASV field separator, as Miller writes it before backslash sequences are read.</summary>
    public const string AsvFs = "\\x1f";

    /// <summary>The ASV record separator.</summary>
    public const string AsvRs = "\\x1e";

    /// <summary>The USV field separator (U+241F as UTF-8 bytes).</summary>
    public const string UsvFs = "\\xe2\\x90\\x9f";

    /// <summary>The USV record separator (U+241E as UTF-8 bytes).</summary>
    public const string UsvRs = "\\xe2\\x90\\x9e";

    /// <summary>Resolves a separator name, or gives the argument back unchanged.</summary>
    public static string Separator(string argument)
        => Separators.TryGetValue(argument, out string? value) ? value : argument;

    /// <summary>Resolves a separator regex name, or gives the argument back unchanged.</summary>
    public static string Regex(string argument)
        => Regexes.TryGetValue(argument, out string? value) ? value : argument;
}
