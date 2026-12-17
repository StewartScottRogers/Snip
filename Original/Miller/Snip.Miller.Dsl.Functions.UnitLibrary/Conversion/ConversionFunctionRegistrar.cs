namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>Adds the implementations of Miller's Conversion function class to a registry.</summary>
internal static class ConversionFunctionRegistrar
{
    /// <summary>Adds this class's implementations to <paramref name="registry"/>. None is ported yet.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => ArgumentNullException.ThrowIfNull(registry);
}
