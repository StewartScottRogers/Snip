using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Parser;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Compiles jq programs: parses them, then checks that every function, variable and label they use is in sight,
/// against the engine's intrinsics, a catalogue of builtins and the host's global variables.
/// </summary>
/// <param name="catalogue">The builtins programs may call.</param>
public sealed class JqCompiler(JqBuiltinCatalogue catalogue)
{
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
            return new JqCompilation(program, parsed.Program, parsed.Errors, catalogue);
        }

        JqResolver resolver = new((name, arity) => JqInterpreter.IsIntrinsic(name, arity) || catalogue.TryFind(name, arity, out _), globalVariables);
        JqNames names = parsed.Program.Definitions.Aggregate(JqNames.Empty, (inner, definition) => resolver.ResolveDefinition(definition, inner));
        if (parsed.Program.Body is not null)
        {
            resolver.Resolve(parsed.Program.Body, names);
        }

        return new JqCompilation(program, parsed.Program, resolver.Errors, catalogue);
    }
}
