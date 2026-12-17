namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Adds the implementations of Miller's Boolean function class to a registry.</summary>
internal static class BooleanFunctionRegistrar
{
    /// <summary>Adds this class's implementations to <paramref name="registry"/>. None is ported yet.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry) => ArgumentNullException.ThrowIfNull(registry);
}
