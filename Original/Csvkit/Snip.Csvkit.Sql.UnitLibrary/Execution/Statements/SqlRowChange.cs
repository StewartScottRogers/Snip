using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>What an UPDATE or an upsert's DO UPDATE makes of one row, not yet written.</summary>
/// <param name="RowId">The row's rowid before the change.</param>
/// <param name="NewRowId">The value assigned to the rowid or its INTEGER PRIMARY KEY, or null when none is.</param>
/// <param name="Row">The new values, before their columns' affinity is applied.</param>
internal sealed record SqlRowChange(long RowId, SqlValue? NewRowId, SqlValue[] Row);

