using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;

namespace Snip.Jq.Evaluator.Modules;

/// <summary>
/// Registers jq-1.8.2's module builtins (src/builtin.c): <c>get_search_list</c>, <c>get_prog_origin</c>,
/// <c>get_jq_origin</c> and <c>modulemeta</c>.
/// </summary>
public static class JqModuleBuiltins
{
    /// <summary>Adds the module builtins to a catalogue.</summary>
    /// <param name="catalogue">The catalogue to fill.</param>
    /// <param name="settings">The search path, origins and files they report on.</param>
    /// <param name="host">The process whose stderr <c>modulemeta</c> writes a module's parse errors to.</param>
    public static void Register(JqBuiltinCatalogue catalogue, JqModuleSettings settings, IJqProcessHost host)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(host);
        catalogue.Register(new JqModuleConstantBuiltin("get_search_list", new Json.Values.JqArray(settings.SearchPaths.Select(path => new Json.Values.JqString(path)))));
        catalogue.Register(new JqModuleConstantBuiltin("get_prog_origin", new Json.Values.JqString(settings.ProgramOrigin)));
        catalogue.Register(new JqModuleConstantBuiltin("get_jq_origin", new Json.Values.JqString(settings.JqOrigin)));
        catalogue.Register(new JqModuleMetaBuiltin(settings, host));
    }
}
