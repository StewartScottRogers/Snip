namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>
/// A SQLAlchemy <c>Table</c> as agate-sql's <c>make_sql_table</c> builds it (table.py lines 180-238): a name, an
/// optional schema, the columns in order and the columns of its one <c>UniqueConstraint</c>, if any.
/// </summary>
/// <param name="Name">The table name.</param>
/// <param name="Schema">The <c>schema</c> argument (<c>--db-schema</c>), or <see langword="null"/>.</param>
/// <param name="Columns">The columns, in the agate table's order.</param>
/// <param name="UniqueConstraint">The columns of the <c>UniqueConstraint</c>, each once, in the order named; empty when there is none.</param>
public sealed record SqlTable(string Name, string? Schema, IReadOnlyList<SqlColumn> Columns, IReadOnlyList<SqlColumn> UniqueConstraint);
