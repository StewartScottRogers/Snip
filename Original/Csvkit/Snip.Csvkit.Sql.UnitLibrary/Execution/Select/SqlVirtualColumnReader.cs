using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// Gives a VIRTUAL generated column's value in a row that has null in its place, and keeps it there (<c>gencol.html</c> 2.1:
/// it is computed when read).
/// </summary>
/// <param name="row">The row of the whole FROM clause, or of the table alone.</param>
/// <param name="offset">Where the table's first column is in the row.</param>
/// <param name="column">The column's position in the table.</param>
/// <returns>The value.</returns>
internal delegate SqlValue SqlVirtualColumnReader(SqlValue[] row, int offset, int column);
