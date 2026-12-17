namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>Adds the implementations of Miller's Boolean function class to a registry.</summary>
internal static class BooleanFunctionRegistrar
{
    /// <summary>
    /// Adds this class's implementations to <paramref name="registry"/>: <c>! != !=~ &amp;&amp; &lt; &lt;= &lt;=&gt; == =~ &gt; &gt;= ?: ?? ??? ^^ ||</c>.
    /// </summary>
    /// <param name="registry">The registry to add to.</param>
    public static void Register(MillerFunctionRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        RegisterLogical(registry);
        RegisterComparisons(registry);
        RegisterMatchesAndSelections(registry);
    }

    private static void RegisterLogical(MillerFunctionRegistry registry)
    {
        registry.Register("!", call => LogicalFunctions.Not(call.Arguments[0]));
        registry.Register("&&", Binary(LogicalFunctions.And));
        registry.Register("||", Binary(LogicalFunctions.Or));
        registry.Register("^^", Binary(LogicalFunctions.Xor));
    }

    private static void RegisterComparisons(MillerFunctionRegistry registry)
    {
        registry.Register("==", Relation(MillerRelation.Equal));
        registry.Register("!=", Relation(MillerRelation.NotEqual));
        registry.Register("<", Relation(MillerRelation.Less));
        registry.Register("<=", Relation(MillerRelation.LessOrEqual));
        registry.Register(">", Relation(MillerRelation.Greater));
        registry.Register(">=", Relation(MillerRelation.GreaterOrEqual));
        registry.Register("<=>", Binary(ComparisonFunctions.Compare));
    }

    private static void RegisterMatchesAndSelections(MillerFunctionRegistry registry)
    {
        registry.Register("=~", Binary(MatchValue));
        registry.Register("!=~", Binary(DoesNotMatchValue));
        registry.Register("?:", call => SelectionFunctions.Choose(call.Arguments[0], call.Arguments[1], call.Arguments[2]));
        registry.Register("??", Binary(SelectionFunctions.AbsentCoalesce));
        registry.Register("???", Binary(SelectionFunctions.AbsentOrEmptyCoalesce));
    }

    private static MillerFunction Binary(Func<MillerValue, MillerValue, MillerValue> operation) =>
        call => operation(call.Arguments[0], call.Arguments[1]);

    private static MillerFunction Relation(MillerRelation relation) =>
        call => ComparisonFunctions.Relate(call.Arguments[0], call.Arguments[1], relation);

    private static MillerValue MatchValue(MillerValue input, MillerValue regex) => RegexMatchFunctions.Match(input, regex).Value;

    private static MillerValue DoesNotMatchValue(MillerValue input, MillerValue regex) => RegexMatchFunctions.DoesNotMatch(input, regex).Value;
}
