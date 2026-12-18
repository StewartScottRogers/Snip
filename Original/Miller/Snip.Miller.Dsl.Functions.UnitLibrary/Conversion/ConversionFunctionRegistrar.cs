namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Adds the implementations of Miller's Conversion function class to a registry.</summary>
internal static class ConversionFunctionRegistrar
{
    /// <summary>Adds every one of Miller's conversion functions to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        TypeCastFunctions.Register(registry);
        BytesFunction.Register(registry);
        NumberFormatFunctions.Register(registry);
        JoinFunctions.Register(registry);
        SplitFunctions.Register(registry);
    }
}
