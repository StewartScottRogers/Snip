namespace Snip.Miller.Dsl.Functions.BooleanFunctions;

/// <summary>
/// Miller's comparison operators <c>== != &lt; &lt;= &gt; &gt;=</c> and <c>&lt;=&gt;</c>, translated from the
/// disposition matrices of mlr 6.24.0's <c>pkg/bifs/cmp.go</c>. Numbers compare as numbers; a number
/// against a string or empty compares as text; booleans compare false before true; an error operand
/// gives an error and an absent one gives absent, and a funct operand gives an error whatever the other is;
/// two bytes values order byte by byte. JSON null is ordered by <see cref="NullComparison"/>.
/// </summary>
public static class ComparisonFunctions
{
    private const string CompareName = "<=>";

    /// <summary>
    /// Where each kind falls when values of different kinds are ordered, by <see cref="MillerValueKind"/>:
    /// numbers, then booleans, strings and empty, bytes, arrays, maps. Absent, error and null never get here.
    /// </summary>
    private static readonly int[] CollatingRanks = [0, 2, 0, 2, 0, 0, 1, 5, 4, 0, 3];

    /// <summary>The operators, by <see cref="MillerRelation"/>.</summary>
    private static readonly string[] RelationNames = ["==", "!=", "<", "<=", ">", ">="];

    /// <summary>Gives <c>a == b</c>, <c>a != b</c>, <c>a &lt; b</c>, <c>a &lt;= b</c>, <c>a &gt; b</c> or <c>a &gt;= b</c>.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <param name="relation">The relation to test.</param>
    /// <returns>
    /// A boolean; absent when an operand is absent; an error when one is an error, or when ordering two
    /// maps or two arrays. Values of kinds Miller does not compare give false (true for <c>!=</c>); two nulls are equal.
    /// </returns>
    public static MillerValue Relate(MillerValue left, MillerValue right, MillerRelation relation)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (EitherIsFunct(left, right))
        {
            return MillerError.UnacceptableTypes(NameOf(relation), left, right);
        }

        if (IsOrdering(relation) && NullComparison.Applies(left, right))
        {
            return NullComparison.Order(left, right, relation);
        }

        MillerValue? undecided = ErrorOrAbsent(NameOf(relation), left, right);
        if (undecided is not null)
        {
            return undecided;
        }

        (double X, double Y)? order = OrderScalars(left, right);
        return order is { } pair ? MillerValue.FromBoolean(Holds(relation, pair.X, pair.Y)) : RelateUnorderable(left, right, relation);
    }

    /// <summary>Gives <c>a &lt;=&gt; b</c>: -1, 0 or 1.</summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>
    /// An int; values of different kinds order numbers, booleans, strings, bytes, arrays, maps. Absent when an
    /// operand is absent; an error when one is an error, or for two maps or two arrays.
    /// </returns>
    public static MillerValue Compare(MillerValue left, MillerValue right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (EitherIsFunct(left, right))
        {
            return MillerError.UnacceptableTypes(CompareName, left, right);
        }

        if (NullComparison.Applies(left, right))
        {
            return NullComparison.Compare(left, right);
        }

        MillerValue? undecided = ErrorOrAbsent(CompareName, left, right);
        if (undecided is not null)
        {
            return undecided;
        }

        (double X, double Y)? order = OrderScalars(left, right);
        return order is { } pair ? MillerValue.FromInt(Sign(pair.X, pair.Y)) : CompareRanks(left, right);
    }

    /// <summary>Compares two strings as Go compares them: by their UTF-8 bytes.</summary>
    /// <param name="left">The left string.</param>
    /// <param name="right">The right string.</param>
    /// <returns>Negative, zero or positive.</returns>
    internal static int CompareText(string left, string right) =>
        System.Text.Encoding.UTF8.GetBytes(left).AsSpan().SequenceCompareTo(System.Text.Encoding.UTF8.GetBytes(right));

    /// <summary>The operator as mlr names it in the reason of an error.</summary>
    private static string NameOf(MillerRelation relation) => RelationNames[(int)relation];

    private static bool IsOrdering(MillerRelation relation) => relation is not (MillerRelation.Equal or MillerRelation.NotEqual);

    private static bool EitherIsFunct(MillerValue left, MillerValue right) =>
        left.Kind == MillerValueKind.Function || right.Kind == MillerValueKind.Function;

    private static MillerValue? ErrorOrAbsent(string name, MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Error || right.Kind == MillerValueKind.Error)
        {
            return MillerError.UnacceptableTypes(name, left, right);
        }

        return left.Kind == MillerValueKind.Absent || right.Kind == MillerValueKind.Absent ? MillerValue.Absent : null;
    }

    /// <summary>
    /// Puts two scalars Miller orders against each other on a number line: two numbers as themselves
    /// (two ints by their exact order), a number or text against text by Go's string order, two
    /// booleans false before true, two bytes values byte by byte.
    /// </summary>
    private static (double X, double Y)? OrderScalars(MillerValue left, MillerValue right)
    {
        if (left.IsNumeric && right.IsNumeric)
        {
            return OrderNumbers(left, right);
        }

        return IsTextual(left) && IsTextual(right)
            ? (Math.Sign(CompareText(left.OutputText, right.OutputText)), 0)
            : OrderBooleansOrBytes(left, right);
    }

    private static (double X, double Y)? OrderBooleansOrBytes(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Bytes && right.Kind == MillerValueKind.Bytes)
        {
            return (left.BytesValue.Span.SequenceCompareTo(right.BytesValue.Span), 0);
        }

        return left.Kind == MillerValueKind.Boolean && right.Kind == MillerValueKind.Boolean
            ? (left.BooleanValue.CompareTo(right.BooleanValue), 0)
            : null;
    }

    /// <summary>Go's <c>float_cmp</c>: -1, 1, or 0 when neither is less, NaN included.</summary>
    private static int Sign(double x, double y)
    {
        if (x < y)
        {
            return -1;
        }

        return x > y ? 1 : 0;
    }

    /// <summary>Orders values of kinds that are not ordered against each other: an error for two maps or two arrays.</summary>
    private static MillerValue CompareRanks(MillerValue left, MillerValue right)
    {
        int leftRank = Rank(left.Kind);
        int rightRank = Rank(right.Kind);
        if (leftRank == rightRank)
        {
            return MillerError.UnacceptableTypes(CompareName, left, right);
        }

        return MillerValue.FromInt(leftRank < rightRank ? -1 : 1);
    }

    private static (double X, double Y) OrderNumbers(MillerValue left, MillerValue right)
    {
        if (left.Kind == MillerValueKind.Int && right.Kind == MillerValueKind.Int)
        {
            return (left.IntValue.CompareTo(right.IntValue), 0);
        }

        return (ToDouble(left), ToDouble(right));
    }

    private static double ToDouble(MillerValue number) =>
        number.Kind == MillerValueKind.Int ? number.IntValue : number.FloatValue;

    private static bool IsTextual(MillerValue value) =>
        value.Kind is MillerValueKind.String or MillerValueKind.Empty or MillerValueKind.Int or MillerValueKind.Float;

    /// <summary>Tells whether a relation holds between two numbers.</summary>
    /// <param name="relation">The relation.</param>
    /// <param name="x">The left number.</param>
    /// <param name="y">The right number.</param>
    /// <returns>Whether it holds.</returns>
    internal static bool Holds(MillerRelation relation, double x, double y) => relation switch
    {
        MillerRelation.Equal => x == y,
        MillerRelation.NotEqual => x != y,
        MillerRelation.Less => x < y,
        MillerRelation.LessOrEqual => x <= y,
        MillerRelation.Greater => x > y,
        _ => x >= y,
    };

    private static MillerValue RelateUnorderable(MillerValue left, MillerValue right, MillerRelation relation)
    {
        if (left.Kind != right.Kind)
        {
            return MillerValue.FromBoolean(relation == MillerRelation.NotEqual);
        }

        if (left.Kind == MillerValueKind.Null)
        {
            return MillerValue.FromBoolean(relation == MillerRelation.Equal);
        }

        return relation switch
        {
            MillerRelation.Equal => MillerValue.FromBoolean(MillerCollectionEquality.AreEqual(left, right)),
            MillerRelation.NotEqual => MillerValue.FromBoolean(!MillerCollectionEquality.AreEqual(left, right)),
            _ => MillerError.UnacceptableTypes(NameOf(relation), left, right),
        };
    }

    private static int Rank(MillerValueKind kind) => CollatingRanks[(int)kind];
}
