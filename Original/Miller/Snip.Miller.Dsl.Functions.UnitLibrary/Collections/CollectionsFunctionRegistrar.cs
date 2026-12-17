namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>Adds the implementations of Miller's Collections function class to a registry.</summary>
internal static class CollectionsFunctionRegistrar
{
    /// <summary>Adds this class's implementations to <paramref name="registry"/>. None is ported yet.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => ArgumentNullException.ThrowIfNull(registry);
}
