using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>How one term of an index orders its entries.</summary>
/// <param name="Collation">The collation of the term's text.</param>
/// <param name="IsDescending">Whether the term is DESC.</param>
public sealed record SqlIndexTerm(SqlCollation Collation, bool IsDescending);
