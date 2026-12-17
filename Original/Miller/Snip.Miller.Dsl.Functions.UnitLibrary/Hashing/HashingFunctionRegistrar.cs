namespace Snip.Miller.Dsl.Functions.HashingFunctions;

/// <summary>Adds the implementations of Miller's Hashing function class to a registry.</summary>
internal static class HashingFunctionRegistrar
{
    /// <summary>Adds every function of Miller's hashing class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        DigestFunctions.Register(registry);
    }
}
