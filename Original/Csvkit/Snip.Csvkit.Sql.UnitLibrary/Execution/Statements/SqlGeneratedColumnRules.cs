using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Execution.Select;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What <c>CREATE TABLE</c> allows of a generated column (<c>gencol.html</c> 2.3; messages observed).</summary>
internal static class SqlGeneratedColumnRules
{
    private const string InPrimaryKey = "generated columns cannot be part of the PRIMARY KEY";

    /// <summary>The column with its <c>AS (...)</c>.</summary>
    /// <param name="column">The column as its constraints before this one made it.</param>
    /// <param name="constraint">The <c>AS (...)</c>.</param>
    /// <param name="isPrimaryKey">Whether one of those was PRIMARY KEY.</param>
    /// <exception cref="SqlException">It has one already, or a DEFAULT before it: <c>error in generated column "b"</c>; or it is the PRIMARY KEY.</exception>
    internal static SqlColumnSchema Generate(SqlColumnSchema column, SqlGeneratedColumnConstraint constraint, bool isPrimaryKey)
    {
        if (column.IsGenerated || column.Default is not null)
        {
            throw new SqlException($"error in generated column \"{column.Name}\"");
        }

        return isPrimaryKey
            ? throw new SqlException(InPrimaryKey)
            : column with { Generated = constraint.Expression, IsStored = constraint.IsStored };
    }

    /// <summary>Refuses a DEFAULT after a column's <c>AS (...)</c>.</summary>
    internal static void RequireNoDefault(SqlColumnSchema column)
    {
        if (column.IsGenerated)
        {
            throw new SqlException("cannot use DEFAULT on a generated column");
        }
    }

    /// <summary>Refuses a generated column as a column of the PRIMARY KEY.</summary>
    internal static void RequireNoPrimaryKey(SqlColumnSchema column)
    {
        if (column.IsGenerated)
        {
            throw new SqlException(InPrimaryKey);
        }
    }

    /// <summary>Refuses a table with nothing to insert into.</summary>
    internal static void RequireAnOrdinaryColumn(IEnumerable<SqlColumnSchema> columns)
    {
        if (columns.All(column => column.IsGenerated))
        {
            throw new SqlException("must have at least one non-generated column");
        }
    }

    /// <summary>
    /// What computes a table's generated columns, once each expression is found to read only the row's own columns, by their
    /// bare names, and to give the same value every time.
    /// </summary>
    /// <returns>Null for a table with none.</returns>
    /// <exception cref="SqlException">An expression is not allowed, or VIRTUAL columns read one another in a circle.</exception>
    internal static SqlGeneratedColumns? ColumnsOf(SqlStatementContext context, SqlTable table)
    {
        SqlExpression[] expressions = [.. table.Columns.Select(column => column.Generated).OfType<SqlExpression>()];
        foreach (SqlExpression expression in expressions)
        {
            RequireAllowed(context, table, expression);
        }

        return expressions.Length > 0 ? new SqlGeneratedColumns(context, table) : null;
    }

    private static void RequireAllowed(SqlStatementContext context, SqlTable table, SqlExpression expression)
    {
        if (SqlExpressionRules.HasSubquery(expression))
        {
            throw new SqlException("subqueries prohibited in generated columns");
        }

        if (SqlExpressionRules.HasParameter(expression))
        {
            throw new SqlException("parameters prohibited in generated columns");
        }

        new SqlReferenceCheck(context.Select.Environment.Functions)
            .Check(expression, new SqlTableRowScope(context, table, null, 0, null) { ReadsRowId = false }, false);
        RequireOneBareValue(expression);
        SqlExpressionRules.RequireDeterministic(expression, "generated columns");
    }

    private static void RequireOneBareValue(SqlExpression expression)
    {
        if (expression is SqlRowValueExpression)
        {
            throw new SqlException("row value misused");
        }

        if (SqlExpressionRules.Nodes(expression).Any(node => node is SqlColumnExpression { Table: not null }))
        {
            throw new SqlException("the \".\" operator prohibited in generated columns");
        }
    }
}
