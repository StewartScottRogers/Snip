namespace Snip.Miller.Dsl.Functions.ArithmeticFunctions;

/// <summary>Adds the implementations of Miller's Arithmetic function class to a registry.</summary>
internal static class ArithmeticFunctionRegistrar
{
    /// <summary>Adds every function of Miller's arithmetic class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        AdditiveFunctions.Register(registry);
        MultiplicativeFunctions.Register(registry);
        PowerFunctions.Register(registry);
        BitwiseFunctions.Register(registry);
        ModularFunctions.Register(registry);
    }
}
