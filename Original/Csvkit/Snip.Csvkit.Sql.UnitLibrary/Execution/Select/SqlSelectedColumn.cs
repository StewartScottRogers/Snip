using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One column of a SELECT's result.</summary>
/// <param name="Name">
/// The name SQLite gives it (<c>lang_select.html</c>, "The result set column names"; observed, sqlite3 3.50.4): its
/// alias; else, for a bare column, the column's declared name; else the expression as written.
/// </param>
/// <param name="Affinity">
/// The expression's affinity (<c>datatype3.html</c> section 3.2): a column's own, a CAST's type's, a COLLATE's operand's,
/// else none. A FROM subquery's column and the right of <c>IN (SELECT ...)</c> compare with it.
/// </param>
/// <param name="ColumnCollation">
/// The collation of the column the expression is, through unary <c>+</c>, CAST and COLLATE, or null when it is no column.
/// </param>
/// <param name="ExplicitCollation">
/// The name of the expression's explicit <c>COLLATE</c>, outermost first, or null. It is looked up only where the
/// collation is used, so <c>SELECT a COLLATE foo</c> alone is no error (observed).
/// </param>
public sealed record SqlSelectedColumn(string Name, SqlAffinity Affinity, SqlCollation? ColumnCollation, string? ExplicitCollation)
{
    /// <summary>
    /// The name the column takes when the SELECT is a subquery in a FROM clause, before duplicates are renamed: its alias;
    /// else a bare column's name as written (<c>t.A</c> is <c>A</c>); else the expression as written (observed).
    /// </summary>
    internal string SourceName { get; init; } = Name;

    /// <summary>
    /// The name the column takes when the SELECT is a view's, before duplicates are renamed: as <see cref="SourceName"/>, but a
    /// column's declared name (<c>t.A</c> of a column declared <c>a</c> is <c>a</c>) (observed).
    /// </summary>
    internal string ViewName { get; init; } = Name;

    /// <summary>The collation a comparison of this column uses: the explicit one, else the column's, else null.</summary>
    /// <returns>The collation, or null when the expression has none.</returns>
    /// <exception cref="SqlException">The explicit collation is not one SQLite knows: <c>no such collation sequence: name</c>.</exception>
    public SqlCollation? FindCollation() => ExplicitCollation is null ? ColumnCollation : SqlCollations.Find(ExplicitCollation);
}
