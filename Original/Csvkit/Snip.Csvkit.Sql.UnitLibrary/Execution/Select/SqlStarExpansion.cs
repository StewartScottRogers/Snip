using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Expands <c>*</c> and <c>table.*</c> (<c>lang_select.html</c> section 2.4): <c>*</c> to every visible column, a USING or
/// NATURAL join's merged columns once; <c>table.*</c> to every column of the sources that name answers to, merged ones
/// included. Errors, observed from sqlite3 3.50.4: <c>no tables specified</c>, <c>no such table: name</c>, and, when two
/// sources of one kind share a name and a column, <c>ambiguous column name: main.x.b</c> (a subquery's kind is <c>*</c>).
/// </summary>
internal static class SqlStarExpansion
{
    /// <summary>The columns a star stands for, in order.</summary>
    internal static IReadOnlyList<SqlBoundColumn> Expand(SqlStarResultColumn star, SqlRelation relation)
    {
        IReadOnlyList<SqlBoundColumn> columns = star.Table is null ? Everything(relation) : OfTable(star.Table, relation);
        foreach (SqlBoundColumn column in columns)
        {
            RequireUnambiguous(column, relation);
        }

        return columns;
    }

    private static IReadOnlyList<SqlBoundColumn> Everything(SqlRelation relation) =>
        relation.Sources.Count > 0 ? relation.Visible : throw new SqlException("no tables specified");

    private static SqlBoundColumn[] OfTable(string table, SqlRelation relation)
    {
        SqlBoundColumn[] columns = [.. relation.Sources.Where(source => source.AnswersTo(null, table)).SelectMany(source => source.BoundColumns())];
        return columns.Length > 0 ? columns : throw new SqlException($"no such table: {table}");
    }

    private static void RequireUnambiguous(SqlBoundColumn column, SqlRelation relation)
    {
        SqlSource source = column.Source;
        if (!column.IsMerged && source.Name is not null && relation.Sources.Any(other => SharesName(other, source, column.Column.Name)))
        {
            throw new SqlException($"ambiguous column name: {source.Qualifier}.{source.Name}.{column.Column.Name}");
        }
    }

    private static bool SharesName(SqlSource other, SqlSource source, string columnName) =>
        !ReferenceEquals(other, source) && other.AnswersTo(null, source.Name!) && SqlNames.Match(other.Qualifier, source.Qualifier) && other.HasColumn(columnName);
}
