using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Finds by key the rows that a WHERE clause can be true for (ADR-0437). It only leaves out rows for which the clause is known not
/// to be true and to raise no error; the caller still evaluates the clause for those it gives. Where that is not certain it gives
/// nothing, and the caller scans.
/// </summary>
/// <param name="evaluator">Evaluates the values the key is compared with.</param>
/// <param name="names">Resolves names, which are checked, the table's own to NULL.</param>
/// <param name="table">The table.</param>
/// <param name="placeOf">
/// The position of the column a name reads, <see cref="OtherOfRow"/> for something else that differs between rows, or null for a
/// name that is the same for every row.
/// </param>
internal sealed class SqlKeyLookup(SqlExpressionEvaluator evaluator, ISqlEvaluationScope names, ISqlKeyedRows table, Func<SqlColumnExpression, int?> placeOf)
{
    /// <summary>The place of a name that reads the row but is no column of it, such as a result column's alias.</summary>
    internal const int OtherOfRow = -1;

    private static readonly HashSet<SqlBinaryOperator> OperatorsThatMayFail = [SqlBinaryOperator.Concatenate, SqlBinaryOperator.ExtractJson, SqlBinaryOperator.ExtractValue];

    // What cannot fail unless a part of it does.
    private static readonly HashSet<Type> TypesHarmlessButForParts =
        [typeof(SqlParameterExpression), typeof(SqlUnaryExpression), typeof(SqlCastExpression), typeof(SqlBetweenExpression), typeof(SqlInListExpression)];

    /// <summary>The rowids, in scan order, of the only rows the clause can be true for, or null when every row must be read.</summary>
    internal IReadOnlyList<long>? Find(SqlExpression where) => table.Count == 0 ? null : FindBy([.. ConjunctsOf(where)]);

    // The conditions joined by AND, in the order they are evaluated, which ends at the first that is false but not at one that is NULL.
    private static IEnumerable<SqlExpression> ConjunctsOf(SqlExpression where) =>
        where is SqlBinaryExpression { Operator: SqlBinaryOperator.And } and ? ConjunctsOf(and.Left).Concat(ConjunctsOf(and.Right)) : [where];

    private IReadOnlyList<long>? FindBy(SqlExpression[] conjuncts)
    {
        SqlExpression[] harmless = [.. conjuncts.TakeWhile(IsHarmless)];
        bool allHarmless = harmless.Length == conjuncts.Length;
        SqlKeyEquality[] equalities = [.. harmless.Select(EqualityOf).OfType<SqlKeyEquality>()];
        if (Array.Exists(equalities, equality => equality.Value.IsNull))
        {
            // Never true, but what follows it is evaluated for every row.
            return allHarmless ? [] : null;
        }

        // A key's NULL makes its equality NULL, so that what follows is evaluated for that row; a rowid is never NULL.
        return table.Keys.Where(key => allHarmless || key.IsRowId).Select(key => FindBy(key, equalities)).FirstOrDefault(rows => rows is not null);
    }

    private static IReadOnlyList<long>? FindBy(SqlRowKey key, SqlKeyEquality[] equalities)
    {
        SqlKeyEquality?[] fitting = [.. key.Terms.Select(term => Array.Find(equalities, equality => equality.Fits(term)))];
        return Array.Exists(fitting, equality => equality is null) ? null : key.Find([.. fitting.Select(equality => equality!.Value)]);
    }

    /// <summary>
    /// Whether evaluating an expression for a row can neither fail nor do anything else that is seen. Functions, subqueries, row
    /// values, COLLATE (whose collation may be unknown) and hexadecimal literals (which may be too big) are not looked into.
    /// </summary>
    private bool IsHarmless(SqlExpression expression) => expression is SqlColumnExpression column
        ? IsHarmlessColumn(column)
        : IsHarmlessButForParts(expression) && SqlExpressionChildren.Of(expression).All(IsHarmless);

    private static bool IsHarmlessButForParts(SqlExpression expression) => expression switch
    {
        SqlLiteralExpression literal => literal.Kind != SqlLiteralKind.HexInteger,
        SqlBinaryExpression binary => !OperatorsThatMayFail.Contains(binary.Operator),
        _ => TypesHarmlessButForParts.Contains(expression.GetType()),
    };

    // One of an outer row that fails, being VIRTUAL, did so when the clause's names were checked.
    private bool IsHarmlessColumn(SqlColumnExpression column) =>
        placeOf(column) is not int place || (place != OtherOfRow && !table.IsComputed(place));

    private bool ReadsRow(SqlExpression expression) =>
        (expression is SqlColumnExpression column && placeOf(column) is not null) || SqlExpressionChildren.Of(expression).Any(ReadsRow);

    private SqlKeyEquality? EqualityOf(SqlExpression conjunct) => conjunct is SqlBinaryExpression { Operator: SqlBinaryOperator.Equal } equal
        ? EqualityOf(equal, equal.Left, equal.Right) ?? EqualityOf(equal, equal.Right, equal.Left)
        : null;

    private SqlKeyEquality? EqualityOf(SqlBinaryExpression equal, SqlExpression key, SqlExpression value)
    {
        if (key is not SqlColumnExpression name || placeOf(name) is not int place || ReadsRow(value))
        {
            return null;
        }

        (SqlOperand column, SqlOperand other) = (evaluator.EvaluateOperand(key, names), evaluator.EvaluateOperand(value, names));
        (SqlAffinity toColumn, SqlAffinity toValue) = SqlComparisonAffinity.ToApply(column.Affinity, other.Affinity);
        if (toColumn != SqlAffinity.None)
        {
            // The comparison converts what the column holds, so its values are not compared as an index has them.
            return null;
        }

        // The collation of the left operand counts first, whichever side the column is on.
        SqlCollation collation = ReferenceEquals(key, equal.Left) ? SqlComparisonCollation.Choose(column, other) : SqlComparisonCollation.Choose(other, column);
        return new SqlKeyEquality(place, SqlAffinityConversion.Apply(other.Value, toValue), collation);
    }
}
