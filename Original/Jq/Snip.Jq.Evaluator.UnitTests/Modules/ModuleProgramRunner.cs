using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Evaluator.UnitTests.Core;
using Snip.Jq.Evaluator.UnitTests.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.UnitTests.Modules;

/// <summary>
/// Compiles and runs a program with modules, the core builtins and the module builtins, giving stdout as compact JSON
/// lines or, when it does not compile, the stderr jq writes (exit 3). The library is a fake disk: <c>/lib</c> is the
/// <c>-L</c> path, <c>/home</c> the home directory, <c>/work</c> the program's directory, <c>/jq/bin</c> jq's.
/// </summary>
internal static class ModuleProgramRunner
{
    public static JqModuleSettings Settings(FakeModuleFiles files, string? home = "/home", string newline = "\n")
    {
        return new JqModuleSettings(files)
        {
            SearchPaths = ["/lib"],
            Home = home,
            ProgramOrigin = "/work",
            JqOrigin = "/jq/bin",
            Newline = newline,
        };
    }

    public static JqCompilation Compile(string program, JqModuleSettings settings, IJqProcessHost? host = null)
    {
        JqBuiltinCatalogue catalogue = CoreProgramRunner.Catalogue(host ?? new FakeProcessHost());
        JqModuleBuiltins.Register(catalogue, settings, host ?? new FakeProcessHost());
        return new JqCompiler(catalogue, settings).Compile(program, []);
    }

    public static string Run(string program, FakeModuleFiles files, string? home = "/home")
    {
        return Run(program, Settings(files, home));
    }

    public static string Run(string program, JqModuleSettings settings, IJqProcessHost? host = null)
    {
        JqCompilation compilation = Compile(program, settings, host);
        if (!compilation.Succeeded)
        {
            return compilation.RenderErrors("\n");
        }

        try
        {
            return string.Join("\n", compilation.Run(JqValue.Null, new JqRunContext()).Select(JqProgramRunner.Dump));
        }
        catch (JqError error)
        {
            return "error: " + error.Message;
        }
    }
}
