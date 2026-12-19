namespace Snip.Miller.Dsl.Evaluator.Verbs;

/// <summary>The verbs that run a Miller DSL program: <c>put</c> and <c>filter</c>.</summary>
public static class DslVerbs
{
    /// <summary>Gets <c>put</c>.</summary>
    public static DslVerb Put { get; } = new("put", PutUsage.Text, (arguments, verbIndex, environment) =>
        new DslVerbCommandLine(arguments, verbIndex, environment, "put", PutUsage.Text).Parse());

    /// <summary>Gets <c>filter</c>.</summary>
    public static DslVerb Filter { get; } = new("filter", FilterUsage.Text, (arguments, verbIndex, environment) =>
        new DslVerbCommandLine(arguments, verbIndex, environment, "filter", FilterUsage.Text).Parse());

    /// <summary>Gets both verbs.</summary>
    public static IReadOnlyList<DslVerb> All { get; } = [Put, Filter];
}
