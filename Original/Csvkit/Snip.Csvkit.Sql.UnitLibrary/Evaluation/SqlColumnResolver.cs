using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Evaluation;

/// <summary>
/// A column reference's value. A name no column has is read as SQLite reads it: unquoted <c>TRUE</c> and <c>FALSE</c>
/// are 1 and 0 (<c>lang_expr.html</c> section 14); an unqualified "double-quoted" name is a string literal
/// (<c>quirks.html</c> section 8, as CPython's SQLite build allows; observed with <c>.dbconfig dqs_dml on</c>, sqlite3
/// 3.50.4); anything else is <c>no such column: name</c>, qualified as written.
/// </summary>
internal static class SqlColumnResolver
{
    /// <summary>The column's operand: its value, affinity and collation, or a literal's with none.</summary>
    /// <exception cref="SqlException">No column has the name and it is no literal.</exception>
    internal static SqlOperand Resolve(SqlColumnExpression column, ISqlEvaluationScope scope)
    {
        if (scope.TryResolveColumn(column, out SqlColumnBinding? binding))
        {
            return new SqlOperand(column, binding.Value, binding.Affinity, binding.Collation);
        }

        return SqlOperand.Plain(column, ReadAsLiteral(column));
    }

    /// <summary>
    /// True when <paramref name="expression"/> is the boolean literal <c>TRUE</c> or <c>FALSE</c>, a bare name no column
    /// has, which the right of IS reads as a truth value.
    /// </summary>
    internal static bool IsBooleanLiteral(SqlExpression expression, ISqlEvaluationScope scope, out bool truth)
    {
        SqlColumnExpression? bareName = expression as SqlColumnExpression;
        bool? literal = bareName is not null && IsBareName(bareName) ? BooleanOf(bareName.Name) : null;
        truth = literal == true;
        return literal is not null && !scope.TryResolveColumn(bareName!, out _);
    }

    private static bool IsBareName(SqlColumnExpression column) =>
        column is { Schema: null, Table: null, IsDoubleQuoted: false };

    private static SqlValue ReadAsLiteral(SqlColumnExpression column)
    {
        if (column.Schema is null && column.Table is null)
        {
            if (column.IsDoubleQuoted)
            {
                return SqlValue.FromText(column.Name);
            }

            if (BooleanOf(column.Name) is bool truth)
            {
                return SqlTruth.ToValue(truth);
            }
        }

        string qualifiedName = string.Join('.', new[] { column.Schema, column.Table, column.Name }.OfType<string>());
        throw new SqlException($"no such column: {qualifiedName}");
    }

    private static bool? BooleanOf(string name) => SqlAsciiCase.ToUpper(name) switch
    {
        "TRUE" => true,
        "FALSE" => false,
        _ => null,
    };
}
