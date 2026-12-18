using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Modules;
using Snip.Jq.Evaluator.Prelude;
using Snip.Jq.Parser;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Compiles jq programs: parses them, links the modules they import and include (with <c>~/.jq</c>), then checks that
/// every function, variable and label they use is in sight, against the engine's intrinsics, a catalogue of builtins,
/// the builtin.jq definitions those reach, the linked modules and the host's global variables.
/// </summary>
/// <param name="catalogue">The builtins programs may call.</param>
/// <param name="modules">Where modules are searched for and read from.</param>
public sealed class JqCompiler(JqBuiltinCatalogue catalogue, JqModuleSettings modules)
{
    /// <summary>
    /// Initializes a new instance of the <see cref="JqCompiler"/> class with no module library: every
    /// <c>import</c> and <c>include</c> fails with <c>module not found</c>.
    /// </summary>
    /// <param name="catalogue">The builtins programs may call.</param>
    public JqCompiler(JqBuiltinCatalogue catalogue)
        : this(catalogue, JqModuleSettings.None)
    {
    }

    /// <summary>
    /// Compiles a program.
    /// </summary>
    /// <param name="program">The program's text.</param>
    /// <param name="globalVariables">The global variables the host will bind (as <c>--arg</c> does), by name without the <c>$</c>.</param>
    /// <returns>The compiled program, or its errors.</returns>
    public JqCompilation Compile(string program, IReadOnlyCollection<string> globalVariables)
    {
        ArgumentNullException.ThrowIfNull(program);
        ArgumentNullException.ThrowIfNull(globalVariables);
        JqParseResult parsed = JqParser.Parse(program);
        if (parsed.Program is null || parsed.Errors.Count > 0)
        {
            return new JqCompilation(program, parsed.Program, parsed.Errors, catalogue, []);
        }

        Func<string, int, bool> isBuiltin = (name, arity) => JqInterpreter.IsIntrinsic(name, arity) || catalogue.TryFind(name, arity, out _);
        (IReadOnlyList<JqFunctionDefinition> prelude, JqNames preludeNames) = JqPrelude.Bind(isBuiltin);
        JqModuleLink link = new JqModuleLinker(modules, isBuiltin, preludeNames).Link(parsed.Program);
        if (link.ErrorCount > 0)
        {
            return new JqCompilation(program, parsed.Program, [], catalogue, [], link);
        }

        JqResolver resolver = new(isBuiltin, [.. globalVariables, .. link.VariableNames]);
        JqNames names = parsed.Program.Definitions.Aggregate(link.Names, (inner, definition) => resolver.ResolveDefinition(definition, inner));
        if (parsed.Program.Body is not null)
        {
            resolver.Resolve(parsed.Program.Body, names);
        }

        JqModuleLink reached = link.ReachedBy(resolver.Errors.Count > 0 ? [] : resolver.Calls);
        return new JqCompilation(program, parsed.Program, resolver.Errors, catalogue, prelude, reached);
    }
}
