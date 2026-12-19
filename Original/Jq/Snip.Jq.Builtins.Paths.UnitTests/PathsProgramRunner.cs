using System.Text;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Reading;
using Snip.Jq.Json.Values;
using Snip.Jq.Json.Writing;

namespace Snip.Jq.Builtins.Paths.UnitTests;

/// <summary>
/// Compiles and runs a program with the core and path builtins registered, giving what jq-1.8.2 prints for it with
/// <c>-c</c>: each output as compact JSON on its own line, an uncaught error as jq's <c>jq: error (at &lt;stdin&gt;:0)</c>
/// line, and a compile error as jq's compile error text.
/// </summary>
internal static class PathsProgramRunner
{
    public static string Run(string program, string input = "null")
    {
        JqCompilation compilation = new JqCompiler(Catalogue()).Compile(program, []);
        if (!compilation.Succeeded)
        {
            return compilation.RenderErrors("\n");
        }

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
            lines.Add("jq: error (at <stdin>:0): " + error.Message);
        }

        return string.Join("\n", lines);
    }

    public static JqBuiltinCatalogue Catalogue()
    {
        JqBuiltinCatalogue catalogue = new();
        JqCoreBuiltins.Register(catalogue, new SilentProcessHost());
        JqPathBuiltins.Register(catalogue);
        return catalogue;
    }

    public static JqValue Read(string json)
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
