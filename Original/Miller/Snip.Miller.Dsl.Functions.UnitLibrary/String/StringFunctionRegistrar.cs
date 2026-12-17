namespace Snip.Miller.Dsl.Functions.StringFunctions;

/// <summary>Adds the implementations of Miller's String function class to a registry.</summary>
internal static class StringFunctionRegistrar
{
    /// <summary>Adds every function of Miller's string class to <paramref name="registry"/>.</summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        CaseFunctions.Register(registry);
        WhitespaceFunctions.Register(registry);
        LengthFunctions.Register(registry);
        SubstringFunctions.Register(registry);
        EncodingFunctions.Register(registry);
        FormatFunctions.Register(registry);
        RegexFunctions.Register(registry);
        LiteralSubstitutionFunctions.Register(registry);
        DotFunction.Register(registry);
    }
}
