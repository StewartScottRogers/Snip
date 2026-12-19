using Snip.Csvkit.Csvclean;
using Snip.Csvkit.Csvcut;
using Snip.Csvkit.Csvformat;
using Snip.Csvkit.Csvgrep;
using Snip.Csvkit.Csvjoin;
using Snip.Csvkit.Csvjson;
using Snip.Csvkit.Csvlook;
using Snip.Csvkit.Csvsort;
using Snip.Csvkit.Csvstack;
using Snip.Csvkit.Csvstat;
using Snip.Csvkit.In2csv;

namespace Snip.Csvkit;

/// <summary>
/// csvkit's fourteen executables by name, each with the part that runs it, or <see langword="null"/> for a tool
/// not yet ported, which answers through <c>NotYetPorted.Report</c> (ADR-0067). One line per tool.
/// </summary>
internal static class CsvkitTools
{
    /// <summary>Gets each csvkit tool's name and the part that runs it, or <see langword="null"/> while it is not yet ported.</summary>
    public static IReadOnlyDictionary<string, CsvkitToolRun?> ByName { get; } = new Dictionary<string, CsvkitToolRun?>(StringComparer.Ordinal)
    {
        ["csvclean"] = CsvcleanTool.Run,
        ["csvcut"] = CsvcutTool.Run,
        ["csvformat"] = CsvformatTool.Run,
        ["csvgrep"] = CsvgrepTool.Run,
        ["csvjoin"] = CsvjoinTool.Run,
        ["csvjson"] = (arguments, input, output, error, environment) => CsvjsonTool.Run(arguments, input, output, error, environment),
        ["csvlook"] = CsvlookTool.Run,
        ["csvpy"] = null,
        ["csvsort"] = CsvsortTool.Run,
        ["csvsql"] = null,
        ["csvstack"] = CsvstackTool.Run,
        ["csvstat"] = CsvstatTool.Run,
        ["in2csv"] = (arguments, input, output, error, environment) => In2csvTool.Run(arguments, input, output, error, environment),
        ["sql2csv"] = null,
    };

    /// <summary>Gets the tool names in ordinal order, as the usage line lists them.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. ByName.Keys.Order(StringComparer.Ordinal)];
}
