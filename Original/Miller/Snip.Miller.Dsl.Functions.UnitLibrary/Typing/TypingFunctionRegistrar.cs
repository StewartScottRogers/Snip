namespace Snip.Miller.Dsl.Functions.TypingFunctions;

/// <summary>Adds the implementations of Miller's Typing function class to a registry.</summary>
internal static class TypingFunctionRegistrar
{
    /// <summary>
    /// Adds every function of Miller's typing class to <paramref name="registry"/>: each <c>is_*</c> predicate,
    /// its <c>asserting_*</c> twin (Miller has none for <c>is_nan</c>), and <c>typeof</c>.
    /// </summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        foreach (KeyValuePair<string, Func<string, MillerValue, bool>> predicate in TypePredicates.All)
        {
            registry.Register(predicate.Key, call => MillerValue.FromBoolean(Test(predicate.Value, call)));
            if (predicate.Key != "is_nan")
            {
                registry.Register(AssertingName(predicate.Key), call => Assert(predicate, call));
            }
        }

        registry.Register("typeof", call => MillerValue.FromString(TypePredicates.TypeNameOfArgument(call)));
    }

    private static string AssertingName(string predicateName) => "asserting_" + predicateName["is_".Length..];

    private static bool Test(Func<string, MillerValue, bool> predicate, MillerFunctionCall call) =>
        predicate(TypePredicates.TypeNameOfArgument(call), call.Arguments[0]);

    private static MillerValue Assert(KeyValuePair<string, Func<string, MillerValue, bool>> predicate, MillerFunctionCall call)
    {
        if (Test(predicate.Value, call))
        {
            return call.Arguments[0];
        }

        // Miller's asserting_nonempty_map names its check is_non_empty_map in the error.
        string reportedName = predicate.Key == "is_nonempty_map" ? "is_non_empty_map" : predicate.Key;
        throw new MillerTypeAssertionException($"mlr: {reportedName} type-assertion failed");
    }
}
