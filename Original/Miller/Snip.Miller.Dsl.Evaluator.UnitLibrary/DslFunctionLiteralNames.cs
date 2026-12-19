namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Names function literals as mlr 6.24.0 does (Go's <c>genFunctionLiteralName</c>):
/// <c>function-literal-000001</c>, <c>-000002</c> and so on, in the order they are compiled. Go counts
/// across the whole process, so a host shares one instance among every <c>put</c> and <c>filter</c>
/// of a <c>then</c> chain.
/// </summary>
public sealed class DslFunctionLiteralNames
{
    private int count;

    /// <summary>Gives the next function literal's name.</summary>
    /// <returns>The name, such as <c>function-literal-000001</c>.</returns>
    public string Next() => $"function-literal-{Interlocked.Increment(ref this.count):D6}";
}
