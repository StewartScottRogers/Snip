namespace Snip.Csvkit.Agatesql.Schema;

/// <summary>
/// A SQLAlchemy <c>Column</c> as agate-sql's <c>make_sql_column</c> builds it (table.py lines 150-177): a name,
/// a type and whether it may hold NULL.
/// </summary>
/// <param name="Name">The column name.</param>
/// <param name="Type">The column type.</param>
/// <param name="Nullable">The <c>nullable</c> argument; SQLAlchemy's default is <see langword="true"/>.</param>
public sealed record SqlColumn(string Name, SqlType Type, bool Nullable);
