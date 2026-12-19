using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A column's DEFAULT, evaluated for each row that takes it and stored with the column's affinity (<c>lang_createtable.html</c> 3.2).</summary>
internal static class SqlDefaultValues
{
    /// <summary>
    /// The value of the column's DEFAULT, NULL without one (observed: <c>TEXT DEFAULT 5</c> stores <c>'5'</c>,
    /// <c>DEFAULT CURRENT_DATE</c> the statement's date).
    /// </summary>
    internal static SqlValue Of(SqlStatementContext context, SqlTable table, int column)
    {
        SqlColumnSchema schema = table.Columns[column];
        if (schema.Default is null)
        {
            return SqlValue.Null;
        }

        SqlExpressionRules.RequireScalarFunctions(schema.Default, context.Select.Environment.Functions);
        SqlValue value = context.Evaluator.Evaluate(schema.Default, new SqlTableRowScope(context, table, null, 0, null));
        return SqlAffinityConversion.Apply(value, schema.Affinity);
    }
}
