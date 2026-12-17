using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Evaluator.UnitTests.Engine;

/// <summary>
/// Compiles and runs a program the way the tests pin jq-1.8.2's answers: every output as compact JSON on its own
/// line, and an uncaught error as the text jq writes after <c>jq: error (at &lt;stdin&gt;:0)</c>.
/// </summary>
internal static class JqProgramRunner
{
    public static string Run(string program, string input = "null", JqBuiltinCatalogue? catalogue = null, JqRunContext? context = null)
    {
        JqCompilation compilation = new JqCompiler(catalogue ?? new JqBuiltinCatalogue()).Compile(program, []);
        Assert.IsTrue(compilation.Succeeded, compilation.RenderErrors("\n"));
        List<string> lines = [];
        try
        {
            foreach (JqValue output in compilation.Run(ReadAll(input).Single(), context ?? new JqRunContext()))
            {
                lines.Add(JqValueDumper.Dump(output, new JqDumpOptions { Pretty = false }));
            }
        }
        catch (JqError error)
        {
            lines.Add(error.IsString ? ": " + error.Message : " (not a string): " + error.Message);
        }

        return string.Join("\n", lines);
    }

    public static string Dump(JqValue value) => JqValueDumper.Dump(value, new JqDumpOptions { Pretty = false });

    public static JqValue[] ReadAll(string json)
    {
        JqInputReader reader = new([Encoding.UTF8.GetBytes(json)], new JqInputOptions(false, false, JqParserOptions.None));
        List<JqValue> values = [];
        for (JqReadResult result = reader.Next(); result.Value is not null; result = reader.Next())
        {
            values.Add(result.Value);
        }

        return [.. values];
    }
}
