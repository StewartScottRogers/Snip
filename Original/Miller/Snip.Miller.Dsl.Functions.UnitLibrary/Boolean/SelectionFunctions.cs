namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Miller's selecting operators <c>?:</c>, <c>??</c> and <c>???</c>, as mlr 6.24.0 gives them
/// (<c>StandardTernaryOperatorNode</c>, <c>AbsentCoalesceOperatorNode</c> and
/// <c>EmptyCoalesceOperatorNode</c> in <c>pkg/dsl/cst/builtin_functions.go</c>). Evaluating only the
/// operand chosen is the evaluator's; given every value, these give Miller's answer.
/// </summary>
public static class SelectionFunctions
{
    /// <summary>Gives <c>c ? a : b</c>.</summary>
    /// <param name="condition">The condition.</param>
    /// <param name="whenTrue">The value when the condition is true.</param>
    /// <param name="whenFalse">The value when the condition is false.</param>
    /// <returns>The chosen value, or an error when the condition is not a boolean.</returns>
    public static MillerValue Choose(MillerValue condition, MillerValue whenTrue, MillerValue whenFalse)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(whenTrue);
        ArgumentNullException.ThrowIfNull(whenFalse);
        if (condition.Kind != MillerValueKind.Boolean)
        {
            return NotABoolean(condition);
        }

        return condition.BooleanValue ? whenTrue : whenFalse;
    }

    /// <summary>Gives the error of <c>a ? b : c</c> whose <c>a</c> is not a boolean.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>The error.</returns>
    public static MillerValue NotABoolean(MillerValue condition) => MillerError.NeededType("?:", condition, "boolean");

    /// <summary>Gives <c>a ?? b</c>: <paramref name="fallback"/> when <paramref name="value"/> is absent, otherwise <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fallback">The value to give in its place.</param>
    /// <returns>The value or the fallback.</returns>
    public static MillerValue AbsentCoalesce(MillerValue value, MillerValue fallback)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(fallback);
        return value.Kind == MillerValueKind.Absent ? fallback : value;
    }

    /// <summary>Gives <c>a ??? b</c>: <paramref name="fallback"/> when <paramref name="value"/> is absent or empty, otherwise <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="fallback">The value to give in its place.</param>
    /// <returns>The value or the fallback.</returns>
    public static MillerValue AbsentOrEmptyCoalesce(MillerValue value, MillerValue fallback)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(fallback);
        return value.Kind is MillerValueKind.Absent or MillerValueKind.Empty ? fallback : value;
    }
}
