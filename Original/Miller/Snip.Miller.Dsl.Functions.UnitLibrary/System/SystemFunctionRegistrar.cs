namespace Snip.Miller.Dsl.Functions.SystemFunctions;

/// <summary>Adds the implementations of Miller's System function class to a registry.</summary>
internal static class SystemFunctionRegistrar
{
    /// <summary>Adds every function of Miller's system class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        SystemInformationFunctions.Register(registry);
        ShellFunction.Register(registry);
        ExecFunction.Register(registry);
        StatFunction.Register(registry);
    }
}
