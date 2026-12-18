using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.UnitTests.Engine;

namespace Snip.Jq.Evaluator.UnitTests.Core;

/// <summary>
/// Runs a program with the core builtins registered, as <see cref="JqProgramRunner"/> pins jq-1.8.2's answers.
/// </summary>
internal static class CoreProgramRunner
{
    public static string Run(string program, string input = "null", IJqProcessHost? host = null)
    {
        return JqProgramRunner.Run(program, input, Catalogue(host ?? new FakeProcessHost()));
    }

    public static JqBuiltinCatalogue Catalogue(IJqProcessHost host)
    {
        JqBuiltinCatalogue catalogue = new();
        JqCoreBuiltins.Register(catalogue, host);
        return catalogue;
    }
}
