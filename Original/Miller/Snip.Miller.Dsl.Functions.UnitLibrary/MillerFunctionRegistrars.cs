using Snip.Miller.Dsl.Functions.ArithmeticFunctions;
using Snip.Miller.Dsl.Functions.BooleanFunctions;
using Snip.Miller.Dsl.Functions.CollectionsFunctions;
using Snip.Miller.Dsl.Functions.ConversionFunctions;
using Snip.Miller.Dsl.Functions.HashingFunctions;
using Snip.Miller.Dsl.Functions.HigherOrderFunctions;
using Snip.Miller.Dsl.Functions.MathFunctions;
using Snip.Miller.Dsl.Functions.StatsFunctions;
using Snip.Miller.Dsl.Functions.StringFunctions;
using Snip.Miller.Dsl.Functions.SystemFunctions;
using Snip.Miller.Dsl.Functions.TimeFunctions;
using Snip.Miller.Dsl.Functions.TypingFunctions;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The registrar list: one registrar per function class, each in its own folder, so a class's
/// functions are added by editing only that folder.
/// </summary>
public static class MillerFunctionRegistrars
{
    /// <summary>Gets every class registrar, in the order of <see cref="MillerFunctionClass"/>.</summary>
    internal static IReadOnlyList<Action<MillerFunctionRegistry>> All { get; } =
    [
        ArithmeticFunctionRegistrar.Register,
        BooleanFunctionRegistrar.Register,
        CollectionsFunctionRegistrar.Register,
        ConversionFunctionRegistrar.Register,
        HashingFunctionRegistrar.Register,
        HigherOrderFunctionRegistrar.Register,
        MathFunctionRegistrar.Register,
        StatsFunctionRegistrar.Register,
        StringFunctionRegistrar.Register,
        SystemFunctionRegistrar.Register,
        TimeFunctionRegistrar.Register,
        TypingFunctionRegistrar.Register,
    ];

    /// <summary>Creates a registry holding every function every class registrar adds.</summary>
    /// <returns>The registry.</returns>
    public static MillerFunctionRegistry CreateRegistry()
    {
        MillerFunctionRegistry registry = new();
        foreach (Action<MillerFunctionRegistry> register in All)
        {
            register(registry);
        }

        return registry;
    }
}
