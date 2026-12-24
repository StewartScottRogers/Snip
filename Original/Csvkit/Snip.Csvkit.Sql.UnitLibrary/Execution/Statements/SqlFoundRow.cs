using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A row an UPDATE found, before it wrote any.</summary>
/// <param name="Row">The row.</param>
/// <param name="Change">What the UPDATE makes of it.</param>
/// <param name="ChangeOf">
/// What the UPDATE makes, when it comes to write it, of another row that a REPLACE has by then put where this one was found, given
/// that row's rowid.
/// </param>
internal sealed record SqlFoundRow(SqlValue[] Row, SqlRowChange Change, Func<long, SqlRowChange> ChangeOf);
