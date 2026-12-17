namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>Adds the implementations of Miller's Math function class to a registry.</summary>
internal static class MathFunctionRegistrar
{
    /// <summary>Adds every function of Miller's math class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        LibraryMathFunctions.Register(registry);
        IntPreservingFunctions.Register(registry);
        BinaryMathFunctions.Register(registry);
        LogisticFitFunction.Register(registry);
        MinMaxFunctions.Register(registry);
        RandomFunctions.Register(registry);
    }
}
