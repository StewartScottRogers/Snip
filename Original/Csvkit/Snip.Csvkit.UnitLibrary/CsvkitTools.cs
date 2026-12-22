using Snip.Csvkit.Csvclean;
using Snip.Csvkit.Csvcut;
using Snip.Csvkit.Csvformat;
using Snip.Csvkit.Csvgrep;
using Snip.Csvkit.Csvjoin;
using Snip.Csvkit.Csvjson;
using Snip.Csvkit.Csvlook;
using Snip.Csvkit.Csvpy;
using Snip.Csvkit.Csvsort;
using Snip.Csvkit.Csvsql;
using Snip.Csvkit.Csvstack;
using Snip.Csvkit.Csvstat;
using Snip.Csvkit.In2csv;
using Snip.Csvkit.Sql2csv;

namespace Snip.Csvkit;

/// <summary>
/// csvkit's fourteen executables by name, each with the part that runs it (ADR-0067). One line per tool.
/// </summary>
internal static class CsvkitTools
{
    /// <summary>Gets each csvkit tool's name and the part that runs it.</summary>
    public static IReadOnlyDictionary<string, CsvkitToolRun> ByName { get; } = new Dictionary<string, CsvkitToolRun>(StringComparer.Ordinal)
    {
        ["csvclean"] = (arguments, input, output, error, environment, _) => CsvcleanTool.Run(arguments, input, output, error, environment),
        ["csvcut"] = (arguments, input, output, error, environment, _) => CsvcutTool.Run(arguments, input, output, error, environment),
        ["csvformat"] = (arguments, input, output, error, environment, _) => CsvformatTool.Run(arguments, input, output, error, environment),
        ["csvgrep"] = (arguments, input, output, error, environment, _) => CsvgrepTool.Run(arguments, input, output, error, environment),
        ["csvjoin"] = (arguments, input, output, error, environment, _) => CsvjoinTool.Run(arguments, input, output, error, environment),
        ["csvjson"] = (arguments, input, output, error, environment, _) => CsvjsonTool.Run(arguments, input, output, error, environment),
        ["csvlook"] = (arguments, input, output, error, environment, _) => CsvlookTool.Run(arguments, input, output, error, environment),
        ["csvpy"] = (arguments, input, output, error, environment, _) => CsvpyTool.Run(arguments, input, output, error, environment),
        ["csvsort"] = (arguments, input, output, error, environment, _) => CsvsortTool.Run(arguments, input, output, error, environment),
        ["csvsql"] = (arguments, input, output, error, environment, databaseFiles) => CsvsqlTool.Run(arguments, input, output, error, environment, databaseFiles),
        ["csvstack"] = (arguments, input, output, error, environment, _) => CsvstackTool.Run(arguments, input, output, error, environment),
        ["csvstat"] = (arguments, input, output, error, environment, _) => CsvstatTool.Run(arguments, input, output, error, environment),
        ["in2csv"] = (arguments, input, output, error, environment, _) => In2csvTool.Run(arguments, input, output, error, environment),
        ["sql2csv"] = (arguments, input, output, error, environment, databaseFiles) => Sql2csvTool.Run(arguments, input, output, error, environment, databaseFiles),
    };

    /// <summary>Gets the tool names in ordinal order, as the usage line lists them.</summary>
    public static IReadOnlyList<string> Names { get; } = [.. ByName.Keys.Order(StringComparer.Ordinal)];
}
