namespace Snip.Miller.Dsl.Functions.StatsFunctions;

/// <summary>Adds the implementations of Miller's Stats function class to a registry.</summary>
internal static class StatsFunctionRegistrar
{
    /// <summary>Adds every function of Miller's stats class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        CountingFunctions.Register(registry);
        MomentFunctions.Register(registry);
        ShapeFunctions.Register(registry);
        PercentileFunctions.Register(registry);
    }
}
