namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One table or subquery of a FROM clause, as name resolution sees it.</summary>
/// <param name="Name">The name a column reference qualifies it by: its alias, else a table's name; null for a subquery without one.</param>
/// <param name="Qualifier">
/// What a <c>*</c> expansion qualifies its columns by, as SQLite's ambiguity message shows it (observed): a table's schema
/// as written, else <c>main</c>; <c>*</c> for a subquery.
/// </param>
/// <param name="AnswersToSchema">
/// True for a table, which <c>schema.name.column</c> also reaches by its alias or name (observed: <c>main.x.a</c> reaches
/// <c>t AS x</c>); false for a subquery.
/// </param>
/// <param name="Columns">Its columns.</param>
/// <param name="Offset">Where its first column sits in a row of the whole FROM clause.</param>
internal sealed record SqlSource(string? Name, string Qualifier, bool AnswersToSchema, IReadOnlyList<SqlTableColumn> Columns, int Offset)
{
    /// <summary>Its columns as references reach them, each at its own place in the row.</summary>
    internal IEnumerable<SqlBoundColumn> BoundColumns() => Columns.Select((_, index) => new SqlBoundColumn(this, index, [Offset + index]));

    /// <summary>True when a reference qualified by <paramref name="table"/> (and <paramref name="schema"/>, if any) reaches it.</summary>
    internal bool AnswersTo(string? schema, string table) =>
        Name is not null && SqlNames.Match(Name, table) && (schema is null || (AnswersToSchema && SqlNames.Match(Qualifier, schema)));

    /// <summary>True when it has a column of that name.</summary>
    internal bool HasColumn(string name) => Columns.Any(column => SqlNames.Match(column.Name, name));
}
