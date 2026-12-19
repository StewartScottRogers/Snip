using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// The comparison operators <c>= &lt;&gt; &lt; &lt;= &gt; &gt;= IS IS NOT</c>. Each pair of operands is compared after
/// applying affinity (<c>datatype3.html</c> section 4.2) with the collation of section 7.1, in section 4.1's order. A
/// NULL operand makes a comparison NULL, except for IS and IS NOT (<c>lang_expr.html</c> section 2). Row values compare
/// item by item (<c>rowvalue.html</c>): equal when every item is, ordered by the first unequal item.
/// </summary>
internal static class SqlComparison
{
    private static readonly Dictionary<SqlBinaryOperator, Func<int, bool>> OrderTests = new()
    {
        [SqlBinaryOperator.Less] = order => order < 0,
        [SqlBinaryOperator.LessOrEqual] = order => order <= 0,
        [SqlBinaryOperator.Greater] = order => order > 0,
        [SqlBinaryOperator.GreaterOrEqual] = order => order >= 0,
    };

    /// <summary>Applies a comparison operator to two sides.</summary>
    /// <exception cref="SqlException"><c>row value misused</c> when the sides are not both scalars or rows of one size.</exception>
    internal static bool? Apply(SqlBinaryOperator comparisonOperator, SqlComparand left, SqlComparand right)
    {
        if (!left.Matches(right))
        {
            throw new SqlException("row value misused");
        }

        return comparisonOperator switch
        {
            SqlBinaryOperator.Equal => AreEqual(left, right),
            SqlBinaryOperator.NotEqual => SqlTruth.Not(AreEqual(left, right)),
            SqlBinaryOperator.Is => AreSame(left, right),
            SqlBinaryOperator.IsNot => !AreSame(left, right),
            _ => Order(OrderTests[comparisonOperator], left, right),
        };
    }

    /// <summary>Three-valued equality of two sides that match: false when any item differs, else NULL when any is NULL.</summary>
    internal static bool? AreEqual(SqlComparand left, SqlComparand right)
    {
        bool sawNull = false;
        for (int index = 0; index < left.Items.Count; index++)
        {
            int? order = Compare(left.Items[index], right.Items[index]);
            if (order is null)
            {
                sawNull = true;
            }
            else if (order != 0)
            {
                return false;
            }
        }

        return sawNull ? null : true;
    }

    /// <summary>Compares two operands; null when either is NULL.</summary>
    /// <exception cref="SqlException">The comparison's explicit collation is unknown.</exception>
    internal static int? Compare(SqlOperand left, SqlOperand right)
    {
        SqlCollation collation = SqlComparisonCollation.Choose(left, right);
        if (left.Value.IsNull || right.Value.IsNull)
        {
            return null;
        }

        (SqlAffinity leftAffinity, SqlAffinity rightAffinity) = SqlComparisonAffinity.ToApply(left.Affinity, right.Affinity);
        SqlValue leftValue = SqlAffinityConversion.Apply(left.Value, leftAffinity);
        SqlValue rightValue = SqlAffinityConversion.Apply(right.Value, rightAffinity);
        return new SqlValueComparer(collation).Compare(leftValue, rightValue);
    }

    private static bool AreSame(SqlComparand left, SqlComparand right)
    {
        for (int index = 0; index < left.Items.Count; index++)
        {
            if (!IsSame(left.Items[index], right.Items[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSame(SqlOperand left, SqlOperand right) =>
        left.Value.IsNull || right.Value.IsNull
            ? left.Value.IsNull && right.Value.IsNull
            : Compare(left, right) == 0;

    private static bool? Order(Func<int, bool> test, SqlComparand left, SqlComparand right)
    {
        for (int index = 0; index < left.Items.Count; index++)
        {
            int? order = Compare(left.Items[index], right.Items[index]);
            if (order is null)
            {
                return null;
            }

            if (order != 0)
            {
                return test(order.Value);
            }
        }

        return test(0);
    }
}
