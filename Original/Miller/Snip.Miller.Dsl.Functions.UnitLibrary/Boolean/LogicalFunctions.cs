namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Miller's logical operators <c>!</c>, <c>&amp;&amp;</c>, <c>||</c> and <c>^^</c>, as mlr 6.24.0 gives them
/// (<c>pkg/bifs/booleans.go</c>, and the absent and empty rules of <c>LogicalANDOperatorNode</c> and
/// <c>LogicalOROperatorNode</c> in <c>pkg/dsl/cst/builtin_functions.go</c>). Short-circuiting, which
/// skips evaluating the right operand, is the evaluator's; given both values, these give Miller's answer.
/// </summary>
public static class LogicalFunctions
{
    private const string NeededType = "absent or boolean";

    /// <summary>Gives <c>!a</c>: the negation of a boolean, otherwise an error.</summary>
    /// <param name="operand">The operand.</param>
    /// <returns>The negated boolean, or an error.</returns>
    public static MillerValue Not(MillerValue operand)
    {
        ArgumentNullException.ThrowIfNull(operand);
        return operand.Kind == MillerValueKind.Boolean ? MillerValue.FromBoolean(!operand.BooleanValue) : MillerError.UnacceptableTypes("!", operand);
    }

    /// <summary>Gives <c>a &amp;&amp; b</c>: false when <paramref name="left"/> is false, absent where an operand is absent.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>A boolean, absent, or an error.</returns>
    public static MillerValue And(MillerValue left, MillerValue right)
    {
        return Combine("&&", left, right, deciding: false, (x, y) => x && y);
    }

    /// <summary>Gives <c>a || b</c>: true when <paramref name="left"/> is true, absent where an operand is absent.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>A boolean, absent, or an error.</returns>
    public static MillerValue Or(MillerValue left, MillerValue right)
    {
        return Combine("||", left, right, deciding: true, (x, y) => x || y);
    }

    /// <summary>Gives <c>a ^^ b</c>: the exclusive or of two booleans, otherwise an error (absent too).</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>A boolean, or an error.</returns>
    public static MillerValue Xor(MillerValue left, MillerValue right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return left.Kind == MillerValueKind.Boolean && right.Kind == MillerValueKind.Boolean
            ? MillerValue.FromBoolean(left.BooleanValue != right.BooleanValue)
            : MillerError.UnacceptableTypes("^^", left);
    }

    /// <summary>The CST nodes' common shape: an error left passes through, an absent or empty left defers to the right, a deciding left is the answer.</summary>
    private static MillerValue Combine(string name, MillerValue left, MillerValue right, bool deciding, Func<bool, bool, bool> combine)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.Kind == MillerValueKind.Error)
        {
            return left;
        }

        if (IsAbsentOrEmpty(left))
        {
            return AfterAbsentOrEmpty(name, left, right);
        }

        return IsBoolean(left, deciding) ? left : Finish(name, left, right, combine);
    }

    private static MillerValue AfterAbsentOrEmpty(string name, MillerValue left, MillerValue right)
    {
        if (right.Kind == MillerValueKind.Error || right.Kind == MillerValueKind.Boolean)
        {
            return right;
        }

        if (right.Kind == MillerValueKind.Absent)
        {
            return MillerValue.Absent;
        }

        return right.Kind == MillerValueKind.Empty && left.Kind == MillerValueKind.Absent ? MillerValue.Absent : MillerError.NeededType(name, right, NeededType);
    }

    private static bool IsAbsentOrEmpty(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Empty;

    private static bool IsBoolean(MillerValue value, bool expected) => value.Kind == MillerValueKind.Boolean && value.BooleanValue == expected;

    private static MillerValue Finish(string name, MillerValue left, MillerValue right, Func<bool, bool, bool> combine)
    {
        if (right.Kind == MillerValueKind.Absent)
        {
            return MillerValue.Absent;
        }

        if (right.Kind != MillerValueKind.Boolean)
        {
            return MillerError.NeededType(name, right, NeededType);
        }

        return left.Kind == MillerValueKind.Boolean
            ? MillerValue.FromBoolean(combine(left.BooleanValue, right.BooleanValue))
            : MillerError.UnacceptableTypes(name, left);
    }
}
