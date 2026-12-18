using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>One row of a select core's result, with the values its ORDER BY sorts it by.</summary>
/// <param name="Values">The result columns' values.</param>
/// <param name="Keys">One value per ORDER BY term.</param>
internal sealed record SqlOutputRow(SqlValue[] Values, SqlValue[] Keys);
