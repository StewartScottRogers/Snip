using Snip.Jq.Builtins.Dates;
using Snip.Jq.Builtins.Math;
using Snip.Jq.Builtins.Paths;
using Snip.Jq.Builtins.Strings;
using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Core;
using Snip.Jq.Evaluator.Modules;

namespace Snip.Jq;

/// <summary>Every builtin library of <c>snip json</c>, registered in one catalogue.</summary>
internal static class JqBuiltinSet
{
    /// <summary>Makes the catalogue a program is compiled against.</summary>
    /// <param name="system">The environment, platform and clock the date builtins read.</param>
    /// <param name="modules">The settings of the module builtins.</param>
    /// <param name="host">The process the core and module builtins report on and write to.</param>
    /// <returns>The catalogue.</returns>
    public static JqBuiltinCatalogue Catalogue(JqSystem system, JqModuleSettings modules, IJqProcessHost host)
    {
        JqBuiltinCatalogue catalogue = new();
        JqCoreBuiltins.Register(catalogue, host);
        JqStringBuiltins.Register(catalogue);
        JqMathBuiltins.Register(catalogue);
        JqPathBuiltins.Register(catalogue);
        JqDateBuiltins.Register(
            catalogue, system.Clock, JqDatePlatforms.FromRuntimeIdentifier(system.RuntimeIdentifier), system.ReadVariable("TZ"), ZoneSource(system), TimeLocale(system));
        JqModuleBuiltins.Register(catalogue, modules, host);
        return catalogue;
    }

    private static string? TimeLocale(JqSystem system) =>
        JqTimeLocale.FromVariables(system.ReadVariable("LC_ALL"), system.ReadVariable("LC_TIME"), system.ReadVariable("LANG"));

    private static JqZoneSource? ZoneSource(JqSystem system) =>
        system.ReadZoneFile is { } read ? new JqZoneSource(read, system.ReadVariable("TZDIR")) : null;
}
