using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A row an UPDATE found, before it wrote any.</summary>
/// <param name="RowId">Its rowid.</param>
/// <param name="Row">The row.</param>
/// <param name="ChangeOf">
/// What the UPDATE makes, when it comes to write it, of the row that is by then where this one was found, given that row's rowid: another
/// one when a REPLACE or a trigger has put it there.
/// </param>
internal sealed record SqlFoundRow(long RowId, SqlValue[] Row, Func<long, SqlRowChange> ChangeOf);
