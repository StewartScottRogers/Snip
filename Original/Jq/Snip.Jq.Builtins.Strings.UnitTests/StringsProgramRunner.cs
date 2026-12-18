using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Strings.UnitTests;

/// <summary>
/// Runs a program with the core and string builtins registered, the way the tests pin jq-1.8.2's answers: every
/// output as compact JSON on its own line, and an uncaught error as the text jq writes after
/// <c>jq: error (at &lt;stdin&gt;:0)</c>. Answers were measured with the pinned binary as <c>jq -c PROGRAM</c>.
/// </summary>
internal static class StringsProgramRunner
{
    public static string Run(string program, string input = "null")
    {
        JqBuiltinCatalogue catalogue = new();
        JqCoreBuiltins.Register(catalogue, new SilentProcessHost());
        JqStringBuiltins.Register(catalogue);
        JqCompilation compilation = new JqCompiler(catalogue).Compile(program, []);
        Assert.IsTrue(compilation.Succeeded, compilation.RenderErrors("\n"));
        List<string> lines = [];
        try
        {
            foreach (JqValue output in compilation.Run(Read(input), new JqRunContext()))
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

    private static JqValue Read(string json)
    {
        JqInputReader reader = new([Encoding.UTF8.GetBytes(json)], new JqInputOptions(false, false, JqParserOptions.None));
        return reader.Next().Value!;
    }

    private sealed class SilentProcessHost : IJqProcessHost
    {
        public JqObject Environment { get; } = new([]);

        public JqValue CurrentFileName => JqValue.Null;

        public int CurrentLine => 0;

        public void WriteDebug(JqValue message)
        {
        }

        public void WriteStderr(JqValue message)
        {
        }
    }
}
