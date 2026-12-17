namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Adds the implementations of Miller's Conversion function class to a registry.</summary>
internal static class ConversionFunctionRegistrar
{
    /// <summary>
    /// Adds Miller's conversion functions to <paramref name="registry"/>: every one but <c>bytes</c>,
    /// which needs a bytes value kind that <c>Snip.Miller.Records</c> does not have yet.
    /// </summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        TypeCastFunctions.Register(registry);
        NumberFormatFunctions.Register(registry);
        JoinFunctions.Register(registry);
        SplitFunctions.Register(registry);
    }
}
