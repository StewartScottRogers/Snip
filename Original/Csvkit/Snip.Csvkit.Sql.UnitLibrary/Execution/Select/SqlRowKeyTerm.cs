using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One term of a <see cref="SqlRowKey"/>.</summary>
/// <param name="Column">The column's position.</param>
/// <param name="Collation">The collation the key compares text under, or null for the rowid, which is never text.</param>
internal sealed record SqlRowKeyTerm(int Column, SqlCollation? Collation);
