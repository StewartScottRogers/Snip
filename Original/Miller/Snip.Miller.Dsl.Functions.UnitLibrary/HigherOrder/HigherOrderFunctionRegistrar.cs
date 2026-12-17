namespace Snip.Miller.Dsl.Functions.HigherOrderFunctions;

/// <summary>Adds the implementations of Miller's HigherOrder function class to a registry.</summary>
internal static class HigherOrderFunctionRegistrar
{
    /// <summary>
    /// Adds this class's implementations to <paramref name="registry"/>: <c>any</c>, <c>apply</c>,
    /// <c>every</c>, <c>fold</c>, <c>reduce</c>, <c>select</c> and <c>sort</c>.
    /// </summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        registry.Register("any", new MillerFunction(PredicateFunctions.Any));
        registry.Register("apply", new MillerFunction(ApplyFunction.Apply));
        registry.Register("every", new MillerFunction(PredicateFunctions.Every));
        registry.Register("fold", new MillerFunction(AccumulatingFunctions.Fold));
        registry.Register("reduce", new MillerFunction(AccumulatingFunctions.Reduce));
        registry.Register("select", new MillerFunction(PredicateFunctions.Select));
        registry.Register("sort", new MillerFunction(SortFunction.Sort));
    }
}
