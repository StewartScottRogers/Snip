using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Evaluation;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// LIMIT and OFFSET (<c>lang_select.html</c> section 4): each is evaluated once, before any row is read, and must be an
/// integer once given NUMERIC affinity (<c>'2'</c>, <c>2.0</c> and <c>' 2 '</c> are; <c>1.5</c>, NULL and a BLOB are
/// <c>datatype mismatch</c>, observed, sqlite3 3.50.4). A negative LIMIT means no limit; a negative OFFSET is zero.
/// </summary>
/// <param name="Count">How many rows to keep, or a negative number for all.</param>
/// <param name="Skipped">How many rows to skip first.</param>
internal sealed record SqlLimitClause(long Count, long Skipped)
{
    /// <summary>Evaluates LIMIT, then OFFSET.</summary>
    /// <exception cref="SqlException">A value is not an integer: <c>datatype mismatch</c>.</exception>
    internal static SqlLimitClause Evaluate(SqlExpression? limit, SqlExpression? offset, SqlSelectFrame scope) =>
        new(ValueOf(limit, scope) ?? -1, ValueOf(offset, scope) ?? 0);

    /// <summary>The rows LIMIT and OFFSET keep, in order.</summary>
    internal IEnumerable<T> Apply<T>(IEnumerable<T> rows)
    {
        IEnumerable<T> kept = rows.Skip((int)Math.Clamp(Skipped, 0, int.MaxValue));
        return Count < 0 ? kept : kept.Take((int)Math.Min(Count, int.MaxValue));
    }

    private static long? ValueOf(SqlExpression? expression, SqlSelectFrame scope)
    {
        if (expression is null)
        {
            return null;
        }

        SqlValue value = SqlAffinityConversion.Apply(scope.Context.Executor.Evaluator.Evaluate(expression, scope), SqlAffinity.Numeric);
        return value.StorageClass == SqlStorageClass.Integer ? value.Integer : throw new SqlException("datatype mismatch", PythonSqliteErrorClass.IntegrityError);
    }
}
