using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>One column of a table as <c>CREATE TABLE</c> declared it (<c>lang_createtable.html</c>).</summary>
/// <param name="Name">The column's name as declared.</param>
/// <param name="DeclaredType">The type SQLite keeps (<c>SqlDeclaredType.Of</c>), which gives the affinity.</param>
/// <param name="Affinity">The column's affinity (<c>datatype3.html</c> section 3.1).</param>
/// <param name="Collation">The column's collation, BINARY unless COLLATE named another.</param>
/// <param name="Default">The DEFAULT expression, or null for NULL.</param>
/// <param name="IsNotNull">Whether a NOT NULL constraint holds the column.</param>
/// <param name="NotNullConflict">The NOT NULL constraint's own ON CONFLICT, or null.</param>
internal sealed record SqlColumnSchema(
    string Name,
    string DeclaredType,
    SqlAffinity Affinity,
    SqlCollation Collation,
    SqlExpression? Default,
    bool IsNotNull,
    SqlConflictResolution? NotNullConflict)
{
    /// <summary>The datatype a STRICT table holds the column's values to, or null in an ordinary table.</summary>
    internal SqlStrictType? StrictType { get; init; }

    /// <summary>What a generated column is computed by, <c>AS (...)</c> (<c>gencol.html</c>), or null for an ordinary column.</summary>
    internal SqlExpression? Generated { get; init; }

    /// <summary>Whether a generated column is STORED: kept in the table's records, unlike a VIRTUAL one.</summary>
    internal bool IsStored { get; init; }

    /// <summary>Whether the column is computed, so that no statement may write to it.</summary>
    internal bool IsGenerated => Generated is not null;

    /// <summary>Whether the column is computed and not in the table's records (<c>fileformat2.html</c> 2.1).</summary>
    internal bool IsVirtual => IsGenerated && !IsStored;
}
