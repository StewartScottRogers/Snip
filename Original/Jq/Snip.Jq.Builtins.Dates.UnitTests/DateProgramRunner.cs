using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Dates.UnitTests;

/// <summary>
/// Runs a jq program with the date builtins registered, rendering what jq-1.8.2 printed for <c>jq -nc</c>: each
/// output as compact JSON on its own line, and an uncaught error as the text after <c>jq: error (at &lt;unknown&gt;)</c>.
/// </summary>
internal static class DateProgramRunner
{
    public static readonly DateTimeOffset MeasuredNow = new(2015, 3, 5, 23, 53, 41, 500, TimeSpan.Zero);

    public static string Run(
        string program, TimeZoneInfo? zone = null, JqDatePlatform platform = JqDatePlatform.Windows, string? zoneVariable = null, JqZoneSource? zoneSource = null,
        string? timeLocale = null)
    {
        JqCompilation compilation = Compile(program, zone, platform, zoneVariable, zoneSource, timeLocale);
        Assert.IsTrue(compilation.Succeeded, compilation.RenderErrors("\n"));
        List<string> lines = [];
        try
        {
            foreach (JqValue output in compilation.Run(JqValue.Null, new JqRunContext()))
            {
                lines.Add(JqValueDumper.Dump(output, new JqDumpOptions { Pretty = false }));
            }
        }
        catch (JqError error)
        {
            lines.Add(": " + error.Message);
        }

        return string.Join("\n", lines);
    }

    public static string CompileErrors(string program) => Compile(program, null, JqDatePlatform.Windows).RenderErrors("\n");

    public static JqValue Parse(string json)
    {
        JqInputReader reader = new([Encoding.UTF8.GetBytes(json)], new JqInputOptions(false, false, JqParserOptions.None));
        return reader.Next().Value!;
    }

    private static JqCompilation Compile(
        string program, TimeZoneInfo? zone, JqDatePlatform platform, string? zoneVariable = null, JqZoneSource? zoneSource = null, string? timeLocale = null)
    {
        JqBuiltinCatalogue catalogue = new();
        JqDateBuiltins.Register(catalogue, new FixedClock(MeasuredNow, zone ?? FixedClock.Arizona), platform, zoneVariable, zoneSource, timeLocale);
        return new JqCompiler(catalogue).Compile(program, []);
    }
}
