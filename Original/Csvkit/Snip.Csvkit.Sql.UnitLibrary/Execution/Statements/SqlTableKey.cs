using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// A table's rowid: the INTEGER PRIMARY KEY column that is its alias, if any (<c>lang_createtable.html</c> 3.5), the
/// PRIMARY KEY's ON CONFLICT, and whether AUTOINCREMENT chooses new rowids (<c>autoinc.html</c>).
/// </summary>
/// <param name="AliasColumn">The INTEGER PRIMARY KEY column's position, or null.</param>
/// <param name="OnConflict">That PRIMARY KEY's own ON CONFLICT, or null.</param>
/// <param name="IsAutoincrement">Whether the INTEGER PRIMARY KEY is AUTOINCREMENT.</param>
internal sealed record SqlTableKey(int? AliasColumn, SqlConflictResolution? OnConflict, bool IsAutoincrement)
{
    /// <summary>A table whose rowid has no alias.</summary>
    internal static SqlTableKey RowIdOnly { get; } = new(null, null, false);
}
