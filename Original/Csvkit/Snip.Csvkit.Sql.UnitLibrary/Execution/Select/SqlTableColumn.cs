using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One column of a table a FROM clause reads.</summary>
/// <param name="Name">The column's name as declared: SQLite names a result column that is a bare column by it.</param>
/// <param name="Affinity">The column's type affinity (<c>datatype3.html</c> section 3.1).</param>
/// <param name="Collation">The column's collating sequence, BINARY unless its definition names another (section 7.1).</param>
public sealed record SqlTableColumn(string Name, SqlAffinity Affinity, SqlCollation Collation);
