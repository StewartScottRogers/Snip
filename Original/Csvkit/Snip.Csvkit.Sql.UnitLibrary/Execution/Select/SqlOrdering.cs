using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// A select core's ORDER BY (<c>lang_select.html</c> section 4). Past any COLLATE, a term that is an integer (signed,
/// hexadecimal) names a result column by its ordinal, else <c>Nth ORDER BY term out of range - should be between 1 and
/// N</c>; a bare name that is a result column's alias names that column, before any FROM column; anything else is an
/// expression, whose names reach the FROM columns first, then the aliases (observed, sqlite3 3.50.4). The collation is
/// the term's COLLATE, else the named result column's, else the column the expression is, else BINARY. Equal rows keep
/// their order.
/// </summary>
internal sealed class SqlOrdering : IComparer<SqlOutputRow>
{
    private readonly IReadOnlyList<SqlOrderingTermPlan> terms;
    private readonly SqlExpressionEvaluator evaluator;

    private SqlOrdering(IReadOnlyList<SqlOrderingTermPlan> terms, SqlExpressionEvaluator evaluator)
    {
        this.terms = terms;
        this.evaluator = evaluator;
    }

    /// <summary>True when there is no ORDER BY.</summary>
    internal bool IsEmpty => terms.Count == 0;

    /// <summary>Plans the terms, checking their names and collations.</summary>
    /// <param name="orderBy">The terms as written.</param>
    /// <param name="projection">The result columns.</param>
    /// <param name="resolver">A frame resolving names against the FROM columns then the aliases, reading no value.</param>
    /// <param name="check">The name check.</param>
    internal static SqlOrdering Plan(IReadOnlyList<SqlOrderingTerm> orderBy, SqlProjection projection, SqlSelectFrame resolver, SqlReferenceCheck check)
    {
        SqlExpressionEvaluator evaluator = resolver.Context.Executor.Evaluator;
        SqlOrderingTermPlan[] terms = [.. orderBy.Select((term, index) => PlanTerm(term, index + 1, projection, resolver, check))];
        return new SqlOrdering(terms, evaluator);
    }

    /// <summary>A row's sort keys: the named result column's value, or the expression's in the frame.</summary>
    internal SqlValue[] KeysOf(SqlSelectFrame frame, SqlValue[] values) =>
        [.. terms.Select(term => term.ResultIndex is int index ? values[index] : evaluator.Evaluate(term.Expression!, frame))];

    /// <inheritdoc/>
    public int Compare(SqlOutputRow? x, SqlOutputRow? y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        for (int index = 0; index < terms.Count; index++)
        {
            int order = terms[index].Compare(x.Keys[index], y.Keys[index]);
            if (order != 0)
            {
                return order;
            }
        }

        return 0;
    }

    private static SqlOrderingTermPlan PlanTerm(SqlOrderingTerm term, int position, SqlProjection projection, SqlSelectFrame resolver, SqlReferenceCheck check)
    {
        SqlExpression sortedBy = SqlColumnNames.WithoutCollate(term.Expression);
        int? resultIndex = OrdinalOf(sortedBy, position, projection.Count, resolver) ?? AliasOf(sortedBy, projection);
        if (resultIndex is null)
        {
            check.Check(term.Expression, resolver, aggregatesAllowed: true);
        }

        SqlCollation collation = CollationOf(term.Expression, resultIndex, projection, resolver) ?? SqlCollations.Binary;
        return new SqlOrderingTermPlan(resultIndex, resultIndex is null ? term.Expression : null, new SqlValueComparer(collation), term);
    }

    private static SqlCollation? CollationOf(SqlExpression expression, int? resultIndex, SqlProjection projection, SqlSelectFrame resolver)
    {
        string? explicitName = SqlComparisonCollation.ExplicitName(expression);
        if (explicitName is not null)
        {
            return SqlCollations.Find(explicitName);
        }

        return resultIndex is int index
            ? projection.Columns[index].FindCollation()
            : SqlExpressionTraits.ColumnCollationOf(SqlColumnNames.WithoutCollate(expression), resolver);
    }

    private static int? OrdinalOf(SqlExpression expression, int position, int count, SqlSelectFrame resolver)
    {
        if (SmallIntegerOf(expression, resolver) is not int ordinal)
        {
            return null;
        }

        return ordinal >= 1 && ordinal <= count
            ? ordinal - 1
            : throw new SqlException(string.Create(CultureInfo.InvariantCulture, $"{SqlOrdinals.Of(position)} ORDER BY term out of range - should be between 1 and {count}"));
    }

    /// <summary>
    /// The ordinal an ORDER BY or GROUP BY term names: an integer literal no greater than 2^31 - 1, with any unary + and -
    /// before it; 2147483648, and so -2147483648, is an expression, not an ordinal (observed, sqlite3 3.50.4). Null when
    /// the term is no such literal.
    /// </summary>
    internal static int? SmallIntegerOf(SqlExpression expression, SqlSelectFrame resolver) => expression switch
    {
        SqlLiteralExpression literal => SmallIntegerOf(literal, resolver),
        SqlUnaryExpression unary => SmallIntegerOf(unary, resolver),
        _ => null,
    };

    private static int? SmallIntegerOf(SqlLiteralExpression literal, SqlSelectFrame resolver)
    {
        if (!IsInteger(literal.Kind))
        {
            return null;
        }

        SqlValue value = resolver.Context.Executor.Evaluator.Evaluate(literal, resolver);
        return value.StorageClass == SqlStorageClass.Integer && IsSmall(value.Integer) ? (int)value.Integer : null;
    }

    private static bool IsInteger(SqlLiteralKind kind) => kind is SqlLiteralKind.Integer or SqlLiteralKind.HexInteger;

    private static bool IsSmall(long integer) => integer is >= 0 and <= int.MaxValue;

    private static int? SmallIntegerOf(SqlUnaryExpression unary, SqlSelectFrame resolver) => unary.Operator switch
    {
        SqlUnaryOperator.Positive => SmallIntegerOf(unary.Operand, resolver),
        SqlUnaryOperator.Negate => -SmallIntegerOf(unary.Operand, resolver),
        _ => null,
    };

    private static int? AliasOf(SqlExpression expression, SqlProjection projection) =>
        expression is SqlColumnExpression { Schema: null, Table: null } column ? projection.IndexOfAlias(column.Name) : null;
}
