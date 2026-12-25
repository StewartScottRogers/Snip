using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A row an UPDATE found, before it wrote any.</summary>
/// <param name="RowId">Its rowid.</param>
/// <param name="Row">The row.</param>
/// <param name="Change">What the UPDATE makes of it; null when that is worked out as it is written, since triggers may change what it reads.</param>
/// <param name="ChangeOf">
/// What the UPDATE makes, when it comes to write it, of another row that a REPLACE or a trigger has by then put where this one was found, given
/// that row's rowid.
/// </param>
internal sealed record SqlFoundRow(long RowId, SqlValue[] Row, SqlRowChange? Change, Func<long, SqlRowChange> ChangeOf);
