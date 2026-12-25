using Snip.Csvkit.Sql.Ast;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>The rows of a view or common table expression with what they came from (<see cref="SqlTableReads"/>).</summary>
/// <param name="Contents">Its columns and rows.</param>
/// <param name="Reads">The tables and views read, by name, each as it was.</param>
internal sealed record SqlKeptContents(SqlTableContents Contents, IReadOnlyDictionary<SqlQualifiedName, object?> Reads)
{
    /// <summary>The database's version when the rows were last known to be current.</summary>
    internal long Version { get; set; }
}
