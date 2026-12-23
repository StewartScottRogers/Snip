using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.UnitTests.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// Runs a program that halts, giving the outputs before the halt, the code it halts with and the stderr text with LF.
/// </summary>
internal static class HaltRunner
{
    public static (string Outputs, int Code, string Stderr) Run(string program, string input = "null")
    {
        JqCompilation compilation = new JqCompiler(CoreProgramRunner.Catalogue(new FakeProcessHost())).Compile(program, []);
        List<string> outputs = [];
        JqHalt halt = Assert.ThrowsExactly<JqHalt>(() =>
        {
            foreach (JqValue output in compilation.Run(JqProgramRunner.ReadAll(input).Single(), new JqRunContext()))
            {
                outputs.Add(JqProgramRunner.Dump(output));
            }
        });
        return (string.Join("\n", outputs), halt.Code, JqMessageText.HaltMessage(halt, "\n"));
    }
}
